using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.LicenseDTOs;
using Marilog.Contracts.Interfaces.Services.SystemServices;

namespace Marilog.Client.Services.SystemServices
{
    public class ShipUnlockService : IShipUnlockService
    {
        private readonly HttpClient _http;
        private const string Base = "api/ship-unlock";

        public ShipUnlockService(HttpClient http) => _http = http;

        public async Task<ShipLicenseFileResponse> IssueShipLicenseAsync(int vesselId, CancellationToken ct = default)
            => await _http.PostApiAsync<ShipLicenseFileResponse>($"{Base}/license/{vesselId}", new { }, ct)
               ?? throw new InvalidOperationException("The ship license could not be created.");

        public Task<IReadOnlyList<IssuedShipLicenseResponse>> GetShipLicensesAsync(CancellationToken ct = default)
            => _http.GetApiListAsync<IssuedShipLicenseResponse>($"{Base}/licenses", ct);

        public async Task<string> GetUnlockCodeAsync(string imoNumber, string requestCode, CancellationToken ct = default)
        {
            var response = await _http.GetCheckedAsync<ApiResponse<string>>(
                $"{Base}/code?imo={Uri.EscapeDataString(imoNumber)}&request={Uri.EscapeDataString(requestCode)}", ct);
            return response?.Data ?? string.Empty;
        }
    }
}