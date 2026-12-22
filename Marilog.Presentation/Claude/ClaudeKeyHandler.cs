using System.Security.Claims;
using System.Text.Encodings.Web;
using Marilog.Contracts.Common;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Marilog.Presentation.Claude
{
    /// <summary>
    /// Signs a request in with the user's personal key ("Authorization: Bearer mlg_...").
    /// It is not the default scheme: a key opens only the endpoints marked with
    /// [Authorize(AuthenticationSchemes = ClaudeKeyHandler.SchemeName)], never the rest of the API.
    /// The permissions are the user's own, read from the database on every request (PermissionHandler).
    /// </summary>
    public sealed class ClaudeKeyHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        ClaudeSettingsStore settings,
        ClaudeKeys keys)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string SchemeName = "ClaudeKey";
        private const string Bearer = "Bearer ";

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var header = Request.Headers.Authorization.ToString();
            if (!header.StartsWith(Bearer, StringComparison.OrdinalIgnoreCase))
                return AuthenticateResult.NoResult();

            if (!settings.Enabled)
                return AuthenticateResult.Fail("Claude is turned off in Marilog. Ask your administrator to turn it on.");

            var user = await keys.FindUserAsync(header[Bearer.Length..].Trim());
            if (user is null)
                return AuthenticateResult.Fail("This key is not valid. Create a new one on the Connect Claude page in Marilog.");

            // The name is what the Audit Log and comments show: "yaseen (Claude)".
            var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, $"{user.UserName} (Claude)")
            ], SchemeName);

            return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
        }

        protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            var result = await HandleAuthenticateOnceSafeAsync();

            Response.StatusCode = StatusCodes.Status401Unauthorized;
            Response.Headers.WWWAuthenticate = "Bearer";
            await Response.WriteAsJsonAsync(new ApiErrorResponse
            {
                Success = false,
                Message = result.Failure?.Message ?? "A Marilog key is required.",
                ErrorCode = "Unauthorized"
            });
        }
    }
}
