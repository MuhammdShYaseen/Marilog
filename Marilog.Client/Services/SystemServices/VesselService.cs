using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Requests.Common;
using Marilog.Contracts.DTOs.Requests.VesselDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using System.Net;
using System.Net.Http.Json;

namespace Marilog.Client.Services.SystemServices
{
    public class VesselService : IVesselService
    {
        private readonly HttpClient _http;
        private const string Base = "api/vessels";

        public VesselService(HttpClient http) => _http = http;

        // ── Queries ───────────────────────────────────────────────────────────────

        public async Task<VesselResponse?> GetByIdAsync(int id, CancellationToken ct = default)
        {
            var http = await _http.GetAsync($"{Base}/{id}", ct);
            if (http.StatusCode == HttpStatusCode.NotFound) return null;
            await http.EnsureSuccessWithMessageAsync(ct);
            var response = await http.Content.ReadFromJsonAsync<ApiResponse<VesselResponse>>(ct);
            return response?.Data;
        }

        public async Task<VesselResponse?> GetByImoAsync(string imoNumber, CancellationToken ct = default)
        {
            var http = await _http.GetAsync($"{Base}/by-imo/{Uri.EscapeDataString(imoNumber)}", ct);
            if (http.StatusCode == HttpStatusCode.NotFound) return null;
            await http.EnsureSuccessWithMessageAsync(ct);
            var response = await http.Content.ReadFromJsonAsync<ApiResponse<VesselResponse>>(ct);
            return response?.Data;
        }

        public async Task<IReadOnlyList<VesselResponse>> GetAllAsync(CancellationToken ct = default)
        {
            var response = await _http.GetCheckedAsync<ApiResponse<IReadOnlyList<VesselResponse>>>(Base, ct);
            return response?.Data ?? [];
        }
        public async Task<IReadOnlyList<VesselLookupResponse>> GetAllAsLookUpAsync(CancellationToken ct = default)
        {
            var response = await _http.GetCheckedAsync<ApiResponse<IReadOnlyList<VesselLookupResponse>>>($"{Base}/lookup", ct);
            return response?.Data ?? []; ;
        }
        public async Task<IReadOnlyList<VesselResponse>> GetActiveAsync(CancellationToken ct = default)
        {
            var response = await _http.GetCheckedAsync<ApiResponse<IReadOnlyList<VesselResponse>>>($"{Base}/active", ct);
            return response?.Data ?? [];
        }

        public async Task<IReadOnlyList<VesselResponse>> GetByCompanyAsync(int companyId, CancellationToken ct = default)
        {
            var response = await _http.GetCheckedAsync<ApiResponse<IReadOnlyList<VesselResponse>>>($"{Base}/by-company/{companyId}", ct);
            return response?.Data ?? [];
        }

        // ── Commands ─────────────────────────────────────────────────────────────

        public async Task<VesselResponse> CreateAsync(int companyId, string vesselName,
            string? imoNumber = null, decimal? grossTonnage = null,
            int? flagCountryId = null, string? notes = null,
            int? vesselTypeId = null,
            CancellationToken ct = default)
        {
            var request = new CreateVesselRequest(companyId, vesselName, imoNumber, grossTonnage, flagCountryId, notes, vesselTypeId);
            var http = await _http.PostAsJsonAsync(Base, request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
            var response = await http.Content.ReadFromJsonAsync<ApiResponse<VesselResponse>>(ct);
            return response!.Data!;
        }

        public async Task<IReadOnlyList<VesselResponse>> CreateRangeAsync(IEnumerable<CreateVesselRequest> commands, CancellationToken ct = default)
        {
            var http = await _http.PostAsJsonAsync($"{Base}/batch", commands, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
            var response = await http.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<VesselResponse>>>(ct);
            return response?.Data ?? [];
        }

        public async Task UpdateAsync(int id, string vesselName,
            string? imoNumber = null, decimal? grossTonnage = null,
            int? flagCountryId = null, string? notes = null,
            int? vesselTypeId = null, int? companyId = null,
            CancellationToken ct = default)
        {
            var request = new UpdateVesselRequest(vesselName, imoNumber, grossTonnage, flagCountryId, notes, vesselTypeId, companyId);
            var http = await _http.PutAsJsonAsync($"{Base}/{id}", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task ActivateAsync(int id, CancellationToken ct = default)
        {
            var http = await _http.PostAsync($"{Base}/{id}/activate", null, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task DeactivateAsync(int id, CancellationToken ct = default)
        {
            var http = await _http.PostAsync($"{Base}/{id}/deactivate", null, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var http = await _http.DeleteAsync($"{Base}/{id}", ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        // ── Certificates ─────────────────────────────────────────────────────────────

        public async Task AddCertificateAsync(int vesselId, UpsertCertificateRequest request, CancellationToken ct = default)
        {
            var http = await _http.PostAsJsonAsync($"{Base}/{vesselId}/certificates", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }
        public async Task AddRangCertificateAsync(int vesselId, IEnumerable<UpsertCertificateRequest> requests, CancellationToken ct = default)
        {
            var http = await _http.PostAsJsonAsync($"{Base}/{vesselId}/certificates/range", requests, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }
        public async Task UpdateCertificateAsync(int vesselId, int index, UpsertCertificateRequest request, CancellationToken ct = default)
        {
            var http = await _http.PutAsJsonAsync($"{Base}/{vesselId}/certificates/{index}", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task RemoveCertificateAsync(int vesselId, int index,
            CancellationToken ct = default)
        {
            var http = await _http.DeleteAsync($"{Base}/{vesselId}/certificates/{index}", ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public Task<IReadOnlyList<CertificateResponse>> GetExpiringCertificates(CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyList<CertificateResponse>> GetExpiredCertificates(CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }

        
    }
}