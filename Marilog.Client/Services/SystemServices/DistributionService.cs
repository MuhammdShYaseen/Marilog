using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Requests.DistributionDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using System.Net.Http.Json;

namespace Marilog.Client.Services.SystemServices
{
    public class DistributionService : IDistributionService
    {
        private readonly HttpClient _http;
        private const string Base = "api/distributions";

        public DistributionService(HttpClient http) => _http = http;

        // ── Queries ───────────────────────────────────────────────────────────────

        public Task<IReadOnlyList<DistributionResponse>> GetAllAsync(CancellationToken ct = default)
            => _http.GetApiListAsync<DistributionResponse>(Base, ct);

        public Task<DistributionResponse?> GetByIdAsync(int id, CancellationToken ct = default)
            => _http.GetApiAsync<DistributionResponse>($"{Base}/{id}", ct);

        public async Task<DistributionPreviewResponse> PreviewAsync(int companyId, DateOnly periodFrom, DateOnly periodTo,
            DateOnly recordDate, int currencyId, CancellationToken ct = default)
            => (await _http.GetApiAsync<DistributionPreviewResponse>(
                $"{Base}/preview?companyId={companyId}&periodFrom={periodFrom:O}&periodTo={periodTo:O}&recordDate={recordDate:O}&currencyId={currencyId}", ct))!;

        // ── Commands ──────────────────────────────────────────────────────────────

        public async Task<int> CreateAsync(DistributionRequest request, CancellationToken ct = default)
        {
            var http = await _http.PostAsJsonAsync(Base, request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
            return (await http.Content.ReadFromJsonAsync<ApiResponse<int>>(ct))!.Data;
        }

        public async Task UpdateAsync(int id, DistributionRequest request, CancellationToken ct = default)
        {
            var http = await _http.PutAsJsonAsync($"{Base}/{id}", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task ApproveAsync(int id, CancellationToken ct = default)
        {
            var http = await _http.PostAsync($"{Base}/{id}/approve", null, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task CancelAsync(int id, CancellationToken ct = default)
        {
            var http = await _http.PostAsync($"{Base}/{id}/cancel", null, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var http = await _http.DeleteAsync($"{Base}/{id}", ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }
    }
}
