using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Requests.LayTimeDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.CharterLaytimeServices;
using System.Net.Http.Json;

namespace Marilog.Client.Services.LaytimeServices
{
    public sealed class LaytimeCalculationService : ILaytimeCalculationService
    {
        private const string Base = "api/LaytimeCalculation";
        private readonly HttpClient _http;
        public LaytimeCalculationService(HttpClient http) => _http = http;

        public async Task<LaytimeCalculationResponse> CreateCalculationAsync(CreateLaytimeCalculationRequest request, CancellationToken ct = default)
        {
            var response = await _http.PostAsJsonAsync(Base, request, ct);
            await response.EnsureSuccessWithMessageAsync(ct);
            var result = await response.Content.ReadFromJsonAsync<ApiResponse<LaytimeCalculationResponse>>(cancellationToken: ct);
            return result?.Data ?? throw new InvalidOperationException("Create calculation failed.");
        }

        public async Task UpdateCalculationAsync(int calculationId, UpdateLaytimeCalculationRequest request, CancellationToken ct = default)
        {
            var response = await _http.PutAsJsonAsync($"{Base}/{calculationId}", request, ct);
            await response.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task DeleteCalculationAsync(int calculationId, CancellationToken ct = default)
        {
            var response = await _http.DeleteAsync($"{Base}/{calculationId}", ct);
            await response.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task<LaytimeCalculationResponse?> GetCalculationAsync(int calculationId, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"{Base}/{calculationId}", ct);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
            await response.EnsureSuccessWithMessageAsync(ct);
            var result = await response.Content.ReadFromJsonAsync<ApiResponse<LaytimeCalculationResponse>>(cancellationToken: ct);
            return result?.Data;
        }

        public async Task<IReadOnlyList<LaytimeCalculationSummaryResponse>> GetCalculationsByVoyageAsync(int voyageId, CancellationToken ct = default)
        {
            var result = await _http.GetCheckedAsync<ApiResponse<IReadOnlyList<LaytimeCalculationSummaryResponse>>>($"{Base}/voyage/{voyageId}", ct);
            return result?.Data ?? Array.Empty<LaytimeCalculationSummaryResponse>();
        }

        public async Task<LaytimeResultResponse> ComputeAsync(int calculationId, CancellationToken ct = default)
        {
            var response = await _http.PostAsync($"{Base}/{calculationId}/compute", null, ct);
            await response.EnsureSuccessWithMessageAsync(ct);
            var result = await response.Content.ReadFromJsonAsync<ApiResponse<LaytimeResultResponse>>(cancellationToken: ct);
            return result?.Data ?? throw new InvalidOperationException("Compute failed.");
        }

        public async Task<LaytimeResultResponse> RecomputeAsync(int calculationId, CancellationToken ct = default)
        {
            var response = await _http.PostAsync($"{Base}/{calculationId}/recompute", null, ct);
            await response.EnsureSuccessWithMessageAsync(ct);
            var result = await response.Content.ReadFromJsonAsync<ApiResponse<LaytimeResultResponse>>(cancellationToken: ct);
            return result?.Data ?? throw new InvalidOperationException("Recompute failed.");
        }

        public async Task FinalizeAsync(int calculationId, CancellationToken ct = default)
        {
            var response = await _http.PostAsync($"{Base}/{calculationId}/finalize", null, ct);
            await response.EnsureSuccessWithMessageAsync(ct);
        }
    }
}
