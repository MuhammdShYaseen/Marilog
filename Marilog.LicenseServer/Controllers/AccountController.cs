using Marilog.LicenseServer.Data;
using Marilog.LicenseServer.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Marilog.LicenseServer.Controllers
{
    /// <summary>Sign-in (password + authenticator code) and sign-out for the control panel.</summary>
    [Route("account")]
    public class AccountController : ControllerBase
    {
        private readonly IDbContextFactory<LicenseDbContext> _dbFactory;
        private readonly IAntiforgery _antiforgery;

        public AccountController(IDbContextFactory<LicenseDbContext> dbFactory, IAntiforgery antiforgery)
        {
            _dbFactory = dbFactory;
            _antiforgery = antiforgery;
        }

        [HttpPost("login")]
        [EnableRateLimiting(RateLimits.SignIn)]
        public async Task<IActionResult> Login(
            [FromForm] string? userName, [FromForm] string? password, [FromForm] string? code, [FromForm] string? returnUrl,
            CancellationToken ct)
        {
            // The form on the sign-in page carries an antiforgery token; a post from another site does not.
            if (!await _antiforgery.IsRequestValidAsync(HttpContext)) return BadRequest();

            var now = DateTime.UtcNow;
            var back = IsLocal(returnUrl) ? returnUrl! : "/admin";
            var name = (userName ?? string.Empty).Trim();

            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var user = await db.AdminUsers.FirstOrDefaultAsync(x => x.UserName == name, ct);

            if (user is null)
                return await FailAsync(db, null, name, "unknown user", back, ct);

            if (user.IsLocked(now))
                return await FailAsync(db, user, name, "locked", back, ct, error: "locked");

            var passwordOk = new PasswordHasher<AdminUser>()
                .VerifyHashedPassword(user, user.PasswordHash, password ?? string.Empty) != PasswordVerificationResult.Failed;
            var step = passwordOk ? Totp.Verify(user.TotpSecret, code, user.LastTotpStep, DateTimeOffset.UtcNow) : null;

            if (step is null)
            {
                user.SignInFailed(now);
                return await FailAsync(db, user, name, passwordOk ? "wrong code" : "wrong password", back, ct);
            }

            user.SignedIn(step.Value);
            db.ActivityLogs.Add(ActivityLog.Create(null, ActivityAction.SignInSucceeded, null, user.UserName, ClientIp, now));
            await db.SaveChangesAsync(ct);

            var identity = new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.UserName)],
                CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

            return LocalRedirect(back);
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return LocalRedirect("/login");
        }

        // The page always says "invalid sign-in": it never tells which part was wrong.
        private async Task<IActionResult> FailAsync(LicenseDbContext db, AdminUser? user, string name, string reason,
            string back, CancellationToken ct, string error = "invalid")
        {
            db.ActivityLogs.Add(ActivityLog.Create(null, ActivityAction.SignInFailed, $"{name}: {reason}",
                user?.UserName ?? "-", ClientIp, DateTime.UtcNow));
            await db.SaveChangesAsync(ct);

            return LocalRedirect($"/login?error={error}&returnUrl={Uri.EscapeDataString(back)}");
        }

        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

        private static bool IsLocal(string? url) =>
            !string.IsNullOrEmpty(url) && url.StartsWith('/') && !url.StartsWith("//") && !url.StartsWith("/\\");
    }
}