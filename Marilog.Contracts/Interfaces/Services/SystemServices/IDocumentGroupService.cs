using Marilog.Contracts.DTOs.Requests.DocumentGroupDTOs;
using Marilog.Contracts.DTOs.Responses;

namespace Marilog.Contracts.Interfaces.Services.SystemServices
{
    public interface IDocumentGroupService
    {
        // ── Queries ───────────────────────────────────────────────────────────────
        Task<IReadOnlyList<DocumentGroupResponse>> GetAllAsync(CancellationToken ct = default);
        Task<DocumentGroupDetailResponse?> GetByIdAsync(int id, CancellationToken ct = default);
        Task<DocumentGroupMembershipResponse> GetByDocumentAsync(int documentId, CancellationToken ct = default);

        // ── Commands ──────────────────────────────────────────────────────────────
        Task<DocumentGroupResponse> CreateAsync(CreateDocumentGroupRequest request, CancellationToken ct = default);
        Task UpdateAsync(int id, UpdateDocumentGroupRequest request, CancellationToken ct = default);
        Task DeleteAsync(int id, CancellationToken ct = default);

        Task AddDocumentsAsync(int id, AddDocumentsToGroupRequest request, CancellationToken ct = default);
        Task RemoveDocumentAsync(int id, int documentId, CancellationToken ct = default);
    }
}