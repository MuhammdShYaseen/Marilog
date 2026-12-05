using Marilog.Contracts.DTOs.LicenseDTOs;
using Marilog.Contracts.Interfaces.Services.SystemServices;

namespace Marilog.Client.Services.License
{
    public class LicenseService : ILicenseService
    {
        private readonly HttpClient _http;
        private const string Base = "api/license";

        public LicenseService(HttpClient http) => _http = http;

        public async Task<LicenseStatusResponse> GetStatusAsync(CancellationToken ct = default)
            => await _http.GetApiAsync<LicenseStatusResponse>($"{Base}/status", ct)
               ?? throw new InvalidOperationException("The license status could not be read.");

        public async Task<LicenseStatusResponse> ActivateAsync(ActivateLicenseRequest request, CancellationToken ct = default)
            => await _http.PostApiAsync<LicenseStatusResponse>($"{Base}/activate", request, ct)
               ?? throw new InvalidOperationException("The license status could not be read.");

        public async Task<LicenseStatusResponse> RefreshAsync(CancellationToken ct = default)
            => await _http.PostApiAsync<LicenseStatusResponse>($"{Base}/refresh", new { }, ct)
               ?? throw new InvalidOperationException("The license status could not be read.");
    }
}