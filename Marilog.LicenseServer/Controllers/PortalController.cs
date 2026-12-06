using System.Security.Claims;
using Marilog.LicenseServer.Data;
using Marilog.LicenseServer.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Marilog.LicenseServer.Controllers
{
    /// <summary>
    /// The forms of the public portal pages (Components/Portal). Each action answers with a redirect:
    /// to the next page, or back with ?error=... shown on the page.
    /// Under /customer, not /portal: a page and a form post on the same address would clash.
    /// </summary>
    [Route("customer")]
    public class PortalController(CustomerService customers, ReleaseService releases, IAntiforgery antiforgery)
        : ControllerBase
    {
        [HttpPost("register")]
        [EnableRateLimiting(RateLimits.Activate)]
        public async Task<IActionResult> Register(
            [FromForm] string? companyName, [FromForm] string? contactName, [FromForm] string? email,
            [FromForm] string? password, [FromForm] string? confirmPassword, CancellationToken ct)
        {
            if (!await antiforgery.IsRequestValidAsync(HttpContext)) return BadRequest();

            if (password != confirmPassword)
                return Back("/portal/register", "The passwords are not the same.");

            try
            {
                await customers.RegisterAsync(companyName, contactName, email, password, ClientIp, ct);
            }
            catch (InvalidOperationException ex)
            {
                return Back("/portal/register", ex.Message);
            }

            return LocalRedirect($"/portal/verify?email={Uri.EscapeDataString(email ?? string.Empty)}");
        }

        [HttpPost("verify")]
        [EnableRateLimiting(RateLimits.SignIn)]
        public async Task<IActionResult> Verify([FromForm] string? email, [FromForm] string? code, CancellationToken ct)
        {
            if (!await antiforgery.IsRequestValidAsync(HttpContext)) return BadRequest();

            int customerId;
            try
            {
                customerId = await customers.VerifyAsync(email, code, PortalUrl, ClientIp, ct);
            }
            catch (InvalidOperationException ex)
            {
                return Back($"/portal/verify?email={Uri.EscapeDataString(email ?? string.Empty)}", ex.Message);
            }

            await SignInAsync(customerId);
            return LocalRedirect("/portal");
        }

        [HttpPost("resend")]
        [EnableRateLimiting(RateLimits.Activate)]
        public async Task<IActionResult> Resend([FromForm] string? email, CancellationToken ct)
        {
            if (!await antiforgery.IsRequestValidAsync(HttpContext)) return BadRequest();

            var page = $"/portal/verify?email={Uri.EscapeDataString(email ?? string.Empty)}";
            try
            {
                await customers.ResendCodeAsync(email, ct);
            }
            catch (InvalidOperationException ex)
            {
                return Back(page, ex.Message);
            }

            return LocalRedirect(page + "&sent=1");
        }

        [HttpPost("login")]
        [EnableRateLimiting(RateLimits.SignIn)]
        public async Task<IActionResult> Login([FromForm] string? email, [FromForm] string? password, CancellationToken ct)
        {
            if (!await antiforgery.IsRequestValidAsync(HttpContext)) return BadRequest();

            var (customerId, needsVerification) = await customers.SignInAsync(email, password, ct);

            if (needsVerification)
            {
                try
                {
                    await customers.ResendCodeAsync(email, ct);
                }
                catch (InvalidOperationException ex)
                {
                    return Back("/portal/login", ex.Message);
                }
                return LocalRedirect($"/portal/verify?email={Uri.EscapeDataString(email ?? string.Empty)}&sent=1");
            }

            if (customerId is null)
                return Back("/portal/login", "The email or password is not correct.");

            await SignInAsync(customerId.Value);
            return LocalRedirect("/portal");
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CustomerAuth.Scheme);
            return LocalRedirect("/portal/login");
        }

        [HttpPost("new-code")]
        [Authorize(AuthenticationSchemes = CustomerAuth.Scheme)]
        public async Task<IActionResult> NewActivationCode(CancellationToken ct)
        {
            if (!await antiforgery.IsRequestValidAsync(HttpContext)) return BadRequest();

            try
            {
                await customers.NewActivationCodeAsync(CustomerAuth.CustomerId(User)!.Value, ct);
            }
            catch (InvalidOperationException ex)
            {
                return Back("/portal", ex.Message);
            }

            return LocalRedirect("/portal");
        }

        [HttpGet("download/{product}")]
        [Authorize(AuthenticationSchemes = CustomerAuth.Scheme)]
        public async Task<IActionResult> Download(ReleaseProduct product, CancellationToken ct)
        {
            var setup = await releases.GetLatestSetupAsync(product, ct);
            if (setup is null) return Back("/portal", "This program is not available for download yet.");

            return PhysicalFile(setup.Value.Path, "application/octet-stream", setup.Value.FileName);
        }

        private async Task SignInAsync(int customerId)
        {
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, customerId.ToString())],
                CustomerAuth.Scheme);
            await HttpContext.SignInAsync(CustomerAuth.Scheme, new ClaimsPrincipal(identity));
        }

        private IActionResult Back(string page, string error) =>
            LocalRedirect($"{page}{(page.Contains('?') ? '&' : '?')}error={Uri.EscapeDataString(error)}");

        private string PortalUrl => $"{Request.Scheme}://{Request.Host}/portal";

        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();
    }
}