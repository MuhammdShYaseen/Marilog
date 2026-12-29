using Marilog.Contracts.DTOs.Requests.DistributionDTOs;
using Marilog.Contracts.DTOs.Responses;

namespace Marilog.Contracts.Interfaces.Services.SystemServices
{
    public interface IDistributionService
    {
        // ── Queries ───────────────────────────────────────────────────────────────
        Task<IReadOnlyList<DistributionResponse>> GetAllAsync(CancellationToken ct = default);
        Task<DistributionResponse?> GetByIdAsync(int id, CancellationToken ct = default);
        Task<DistributionPreviewResponse> PreviewAsync(int companyId, DateOnly periodFrom, DateOnly periodTo,
            DateOnly recordDate, int currencyId, CancellationToken ct = default);

        // ── Commands ──────────────────────────────────────────────────────────────
        Task<int> CreateAsync(DistributionRequest request, CancellationToken ct = default);
        Task UpdateAsync(int id, DistributionRequest request, CancellationToken ct = default);
        Task ApproveAsync(int id, CancellationToken ct = default);
        Task CancelAsync(int id, CancellationToken ct = default);
        Task DeleteAsync(int id, CancellationToken ct = default);
    }
}
