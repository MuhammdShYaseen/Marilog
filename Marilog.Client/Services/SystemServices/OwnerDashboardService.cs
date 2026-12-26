using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;

namespace Marilog.Client.Services.SystemServices
{
    public class OwnerDashboardService : IOwnerDashboardService
    {
        private readonly HttpClient _http;

        public OwnerDashboardService(HttpClient http) => _http = http;

        public async Task<OwnerDashboardResponse> GetAsync(CancellationToken ct = default)
        {
            var response = await _http.GetCheckedAsync<ApiResponse<OwnerDashboardResponse>>("api/owner/dashboard", ct);
            return response!.Data!;
        }
    }
}