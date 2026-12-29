using Marilog.Contracts.DTOs.Requests.ShareholdingDTOs;
using Marilog.Contracts.DTOs.Responses;

namespace Marilog.Contracts.Interfaces.Services.SystemServices
{
    public interface IShareholdingService
    {
        // ── Queries ───────────────────────────────────────────────────────────────
        // Who owns the company: every row with its history, or only the holders on one date.
        Task<IReadOnlyList<ShareholdingResponse>> GetByCompanyAsync(int companyId, DateOnly? onDate = null, CancellationToken ct = default);
        // What a party owns, history included.
        Task<IReadOnlyList<ShareholdingResponse>> GetByHolderAsync(int holderId, CancellationToken ct = default);

        // ── Commands ──────────────────────────────────────────────────────────────
        Task SaveAsync(int companyId, SaveShareholdingsRequest request, CancellationToken ct = default);
        Task TransferAsync(int companyId, TransferSharesRequest request, CancellationToken ct = default);
    }
}
