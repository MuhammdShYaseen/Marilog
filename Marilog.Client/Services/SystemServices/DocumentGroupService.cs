using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Requests.DocumentGroupDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using System.Net.Http.Json;

namespace Marilog.Client.Services.SystemServices
{
    public class DocumentGroupService : IDocumentGroupService
    {
        private readonly HttpClient _http;
        private const string Base = "api/document-groups";

        public DocumentGroupService(HttpClient http) => _http = http;

        // ── Queries ───────────────────────────────────────────────────────────────

        public async Task<IReadOnlyList<DocumentGroupResponse>> GetAllAsync(CancellationToken ct = default)
        {
            var response = await _http.GetCheckedAsync<ApiResponse<IReadOnlyList<DocumentGroupResponse>>>(Base, ct);
            return response?.Data ?? [];
        }

        public async Task<DocumentGroupDetailResponse?> GetByIdAsync(int id, CancellationToken ct = default)
        {
            var response = await _http.GetCheckedAsync<ApiResponse<DocumentGroupDetailResponse>>($"{Base}/{id}", ct);
            return response?.Data;
        }

        public async Task<DocumentGroupMembershipResponse> GetByDocumentAsync(int documentId, CancellationToken ct = default)
        {
            var response = await _http.GetCheckedAsync<ApiResponse<DocumentGroupMembershipResponse>>($"{Base}/by-document/{documentId}", ct);
            return response?.Data ?? new();
        }

        // ── Commands ──────────────────────────────────────────────────────────────

        public async Task<DocumentGroupResponse> CreateAsync(CreateDocumentGroupRequest request, CancellationToken ct = default)
        {
            var http = await _http.PostAsJsonAsync(Base, request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
            var response = await http.Content.ReadFromJsonAsync<ApiResponse<DocumentGroupResponse>>(ct);
            return response!.Data!;
        }

        public async Task UpdateAsync(int id, UpdateDocumentGroupRequest request, CancellationToken ct = default)
        {
            var http = await _http.PutAsJsonAsync($"{Base}/{id}", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var http = await _http.DeleteAsync($"{Base}/{id}", ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task AddDocumentsAsync(int id, AddDocumentsToGroupRequest request, CancellationToken ct = default)
        {
            var http = await _http.PostAsJsonAsync($"{Base}/{id}/documents", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task RemoveDocumentAsync(int id, int documentId, CancellationToken ct = default)
        {
            var http = await _http.DeleteAsync($"{Base}/{id}/documents/{documentId}", ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }
    }
}