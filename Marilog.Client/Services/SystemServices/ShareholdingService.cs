using Marilog.Contracts.DTOs.Requests.ShareholdingDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using System.Net.Http.Json;

namespace Marilog.Client.Services.SystemServices
{
    public class ShareholdingService : IShareholdingService
    {
        private readonly HttpClient _http;
        private const string Base = "api/shareholdings";

        public ShareholdingService(HttpClient http) => _http = http;

        // ── Queries ───────────────────────────────────────────────────────────────

        public Task<IReadOnlyList<ShareholdingResponse>> GetByCompanyAsync(int companyId, DateOnly? onDate = null, CancellationToken ct = default)
            => _http.GetApiListAsync<ShareholdingResponse>(
                $"{Base}/by-company/{companyId}" + (onDate is { } date ? $"?onDate={date:O}" : ""), ct);

        public Task<IReadOnlyList<ShareholdingResponse>> GetByHolderAsync(int holderId, CancellationToken ct = default)
            => _http.GetApiListAsync<ShareholdingResponse>($"{Base}/by-holder/{holderId}", ct);

        // ── Commands ──────────────────────────────────────────────────────────────

        public async Task SaveAsync(int companyId, SaveShareholdingsRequest request, CancellationToken ct = default)
        {
            var http = await _http.PutAsJsonAsync($"{Base}/by-company/{companyId}", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task TransferAsync(int companyId, TransferSharesRequest request, CancellationToken ct = default)
        {
            var http = await _http.PostAsJsonAsync($"{Base}/by-company/{companyId}/transfer", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }
    }
}
