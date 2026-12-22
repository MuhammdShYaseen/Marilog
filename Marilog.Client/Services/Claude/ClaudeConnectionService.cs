using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.ClaudeDTOs;
using Marilog.Contracts.Interfaces.Services.Claude;
using System.Net.Http.Json;

namespace Marilog.Client.Services.Claude
{
    // Failures throw with the server's message, same as UserManagementService.
    public class ClaudeConnectionService : IClaudeConnectionService
    {
        private readonly HttpClient _http;
        private const string Base = "api/claude";

        public ClaudeConnectionService(HttpClient http) => _http = http;

        public async Task<ClaudeConnectionResponse> GetAsync(CancellationToken ct = default)
            => (await _http.GetCheckedAsync<ApiResponse<ClaudeConnectionResponse>>(Base, ct))?.Data
               ?? throw new InvalidOperationException("The Claude connection could not be read.");

        public async Task SetEnabledAsync(bool enabled, CancellationToken ct = default)
        {
            using var response = await _http.PutAsJsonAsync($"{Base}/enabled", new SetClaudeEnabledRequest(enabled), ct);
            await response.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task<ClaudeKeyResponse> CreateKeyAsync(CancellationToken ct = default)
        {
            using var response = await _http.PostAsync($"{Base}/key", null, ct);
            await response.EnsureSuccessWithMessageAsync(ct);
            return (await response.Content.ReadFromJsonAsync<ApiResponse<ClaudeKeyResponse>>(ct))?.Data
                   ?? throw new InvalidOperationException("The key could not be created.");
        }

        public async Task RevokeKeyAsync(CancellationToken ct = default)
        {
            using var response = await _http.DeleteAsync($"{Base}/key", ct);
            await response.EnsureSuccessWithMessageAsync(ct);
        }
    }
}
