using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Requests.ManagementAgreementDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using System.Net.Http.Json;

namespace Marilog.Client.Services.SystemServices
{
    public class ManagementAgreementService : IManagementAgreementService
    {
        private readonly HttpClient _http;
        private const string Base = "api/management-agreements";

        public ManagementAgreementService(HttpClient http) => _http = http;

        public Task<IReadOnlyList<ManagementAgreementResponse>> GetByVesselAsync(int vesselId, CancellationToken ct = default)
            => _http.GetApiListAsync<ManagementAgreementResponse>($"{Base}/by-vessel/{vesselId}", ct);

        public async Task<ManagementAgreementResponse> CreateAsync(ManagementAgreementRequest request, CancellationToken ct = default)
        {
            var http = await _http.PostAsJsonAsync(Base, request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
            var response = await http.Content.ReadFromJsonAsync<ApiResponse<ManagementAgreementResponse>>(ct);
            return response!.Data!;
        }

        public async Task UpdateAsync(int id, ManagementAgreementRequest request, CancellationToken ct = default)
        {
            var http = await _http.PutAsJsonAsync($"{Base}/{id}", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var http = await _http.DeleteAsync($"{Base}/{id}", ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }
    }
}
