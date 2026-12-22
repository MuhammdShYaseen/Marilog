using Marilog.Contracts.DTOs.ClaudeDTOs;
using Marilog.Contracts.Interfaces.Services.Claude;
using Marilog.Infrastructure.Models.Identity;
using Microsoft.AspNetCore.Identity;

namespace Marilog.Presentation.Claude
{
    /// <summary>The Connect Claude page: the switch and the signed-in user's own key.</summary>
    public sealed class ClaudeConnectionService(
        ClaudeSettingsStore settings,
        ClaudeKeys keys,
        UserManager<User> userManager,
        IHttpContextAccessor httpContextAccessor,
        ILogger<ClaudeConnectionService> logger) : IClaudeConnectionService
    {
        private HttpContext Http => httpContextAccessor.HttpContext!;

        public async Task<ClaudeConnectionResponse> GetAsync(CancellationToken ct = default)
        {
            var user = await CurrentUserAsync();
            return new ClaudeConnectionResponse(
                settings.Enabled,
                ClaudePackage.Exists ? $"{Http.Request.Scheme}://{Http.Request.Host}/api/claude/download" : null,
                await keys.GetCreatedAtAsync(user),
                keys.GetLastUsedAt(user));
        }

        public async Task SetEnabledAsync(bool enabled, CancellationToken ct = default)
        {
            await settings.SetEnabledAsync(enabled, ct);
            logger.LogInformation("Claude turned {State} by {UserName}", enabled ? "on" : "off", Http.User.Identity?.Name);
        }

        public async Task<ClaudeKeyResponse> CreateKeyAsync(CancellationToken ct = default)
        {
            if (!settings.Enabled)
                throw new InvalidOperationException("Claude is turned off in Marilog. Ask your administrator to turn it on.");

            var user = await CurrentUserAsync();
            var key = await keys.CreateAsync(user);
            logger.LogInformation("Claude key created by {UserName}", user.UserName);
            return new ClaudeKeyResponse(key);
        }

        public async Task RevokeKeyAsync(CancellationToken ct = default)
        {
            var user = await CurrentUserAsync();
            await keys.RevokeAsync(user);
            logger.LogInformation("Claude key removed by {UserName}", user.UserName);
        }

        private async Task<User> CurrentUserAsync()
            => await userManager.GetUserAsync(Http.User) is { IsActive: true } user
                ? user
                : throw new UnauthorizedAccessException("Your session has expired. Please sign in again.");
    }
}
