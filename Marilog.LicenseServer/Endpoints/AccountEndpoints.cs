using System.Security.Claims;
using Marilog.LicenseServer.Data;
using Marilog.LicenseServer.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Marilog.LicenseServer.Endpoints
{
    /// <summary>Sign-in (password + authenticator code) and sign-out for the control panel.</summary>
    public static class AccountEndpoints
    {
        public static void MapAccountEndpoints(this WebApplication app)
        {
            app.MapPost("/account/login", SignInAsync).RequireRateLimiting(RateLimits.SignIn);

            app.MapPost("/account/logout", async (HttpContext http) =>
            {
                await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Results.LocalRedirect("/login");
            });
        }

        private static async Task<IResult> SignInAsync(
            [FromForm] string? userName, [FromForm] string? password, [FromForm] string? code, [FromForm] string? returnUrl,
            HttpContext http, IDbContextFactory<LicenseDbContext> dbFactory, CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            var back = IsLocal(returnUrl) ? returnUrl! : "/";
            var name = (userName ?? string.Empty).Trim();
            var ip = ClientApiEndpoints.Ip(http);

            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var user = await db.AdminUsers.FirstOrDefaultAsync(x => x.UserName == name, ct);

            if (user is null)
                return await FailAsync(db, null, name, ip, "unknown user", back, ct);

            if (user.IsLocked(now))
                return await FailAsync(db, user, name, ip, "locked", back, ct, error: "locked");

            var passwordOk = new PasswordHasher<AdminUser>()
                .VerifyHashedPassword(user, user.PasswordHash, password ?? string.Empty) != PasswordVerificationResult.Failed;
            var step = passwordOk ? Totp.Verify(user.TotpSecret, code, user.LastTotpStep, DateTimeOffset.UtcNow) : null;

            if (step is null)
            {
                user.SignInFailed(now);
                return await FailAsync(db, user, name, ip, passwordOk ? "wrong code" : "wrong password", back, ct);
            }

            user.SignedIn(step.Value);
            db.ActivityLogs.Add(ActivityLog.Create(null, ActivityAction.SignInSucceeded, null, user.UserName, ip, now));
            await db.SaveChangesAsync(ct);

            var identity = new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.UserName)],
                CookieAuthenticationDefaults.AuthenticationScheme);
            await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

            return Results.LocalRedirect(back);
        }

        // The page always says "invalid sign-in": it never tells which part was wrong.
        private static async Task<IResult> FailAsync(LicenseDbContext db, AdminUser? user, string name, string? ip,
            string reason, string back, CancellationToken ct, string error = "invalid")
        {
            db.ActivityLogs.Add(ActivityLog.Create(null, ActivityAction.SignInFailed, $"{name}: {reason}",
                user?.UserName ?? "-", ip, DateTime.UtcNow));
            await db.SaveChangesAsync(ct);

            return Results.LocalRedirect($"/login?error={error}&returnUrl={Uri.EscapeDataString(back)}");
        }

        private static bool IsLocal(string? url) =>
            !string.IsNullOrEmpty(url) && url.StartsWith('/') && !url.StartsWith("//") && !url.StartsWith("/\\");
    }
}