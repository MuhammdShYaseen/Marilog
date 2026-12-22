using System.Security.Claims;
using Marilog.LicenseServer.Data;
using Marilog.LicenseServer.Interfaces;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Marilog.LicenseServer.Controllers
{
    /// <summary>
    /// The forms of the public portal pages (Components/Portal). Each action answers with a redirect:
    /// to the next page, or back with ?error=... shown on the page (BackOnErrorAttribute).
    /// Under /customer, not /portal: a page and a form post on the same address would clash.
    /// </summary>
    [Route("customer")]
    public class PortalController : ControllerBase
    {
        private readonly ICustomerService _customers;
        private readonly IReleaseService _releases;
        private readonly IAntiforgery _antiforgery;

        public PortalController(ICustomerService customers, IReleaseService releases, IAntiforgery antiforgery)
        {
            _customers = customers;
            _releases = releases;
            _antiforgery = antiforgery;
        }

        [HttpPost("register")]
        [BackOnError("/portal/register")]
        [EnableRateLimiting(RateLimits.Activate)]
        public async Task<IActionResult> Register(
            [FromForm] string? companyName, [FromForm] string? contactName, [FromForm] string? email,
            [FromForm] string? password, [FromForm] string? confirmPassword, CancellationToken ct)
        {
            if (!await _antiforgery.IsRequestValidAsync(HttpContext)) return BadRequest();

            if (password != confirmPassword)
                return Back("/portal/register", "The passwords are not the same.");

            await _customers.RegisterAsync(companyName, contactName, email, password, ClientIp, ct);

            return LocalRedirect($"/portal/verify?email={Uri.EscapeDataString(email ?? string.Empty)}");
        }

        [HttpPost("verify")]
        [BackOnError("/portal/verify", KeepEmail = true)]
        [EnableRateLimiting(RateLimits.SignIn)]
        public async Task<IActionResult> Verify([FromForm] string? email, [FromForm] string? code, CancellationToken ct)
        {
            if (!await _antiforgery.IsRequestValidAsync(HttpContext)) return BadRequest();

            var customerId = await _customers.VerifyAsync(email, code, PortalUrl, ClientIp, ct);

            await SignInAsync(customerId);
            return LocalRedirect("/portal");
        }

        [HttpPost("resend")]
        [BackOnError("/portal/verify", KeepEmail = true)]
        [EnableRateLimiting(RateLimits.Activate)]
        public async Task<IActionResult> Resend([FromForm] string? email, CancellationToken ct)
        {
            if (!await _antiforgery.IsRequestValidAsync(HttpContext)) return BadRequest();

            await _customers.ResendCodeAsync(email, ct);

            return LocalRedirect($"/portal/verify?email={Uri.EscapeDataString(email ?? string.Empty)}&sent=1");
        }

        [HttpPost("login")]
        [BackOnError("/portal/login")]
        [EnableRateLimiting(RateLimits.SignIn)]
        public async Task<IActionResult> Login([FromForm] string? email, [FromForm] string? password, CancellationToken ct)
        {
            if (!await _antiforgery.IsRequestValidAsync(HttpContext)) return BadRequest();

            var (customerId, needsVerification) = await _customers.SignInAsync(email, password, ct);

            if (needsVerification)
            {
                await _customers.ResendCodeAsync(email, ct);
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
        [BackOnError("/portal")]
        [Authorize(AuthenticationSchemes = CustomerAuth.Scheme)]
        public async Task<IActionResult> NewActivationCode(CancellationToken ct)
        {
            if (!await _antiforgery.IsRequestValidAsync(HttpContext)) return BadRequest();

            await _customers.NewActivationCodeAsync(CustomerAuth.CustomerId(User)!.Value, ClientIp, ct);

            return LocalRedirect("/portal");
        }

        [HttpGet("download/{product}")]
        [Authorize(AuthenticationSchemes = CustomerAuth.Scheme)]
        public async Task<IActionResult> Download(ReleaseProduct product, CancellationToken ct)
        {
            var setup = await _releases.GetLatestSetupAsync(product, ct);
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
            LocalRedirect($"{page}?error={Uri.EscapeDataString(error)}");

        private string PortalUrl => $"{Request.Scheme}://{Request.Host}/portal";

        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();
    }
}