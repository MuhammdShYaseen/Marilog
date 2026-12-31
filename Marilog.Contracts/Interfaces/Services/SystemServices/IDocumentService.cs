using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Reports.DocumentReports;
using Marilog.Contracts.DTOs.Reports.PaymentReports;
using Marilog.Contracts.DTOs.Requests.DocumentAdjustmentDTOs;
using Marilog.Contracts.DTOs.Requests.DocumentDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Kernel.Enums;


namespace Marilog.Contracts.Interfaces.Services.SystemServices
{
    public interface IDocumentService
    {
        // ── Queries ───────────────────────────────────────────────────────────────
        Task<DocumentResponse?>              GetByIdAsync(int id, bool treeView = false, CancellationToken ct = default);
        Task<DocumentResponse?>              GetWithItemsAsync(int id, bool treeView = false, CancellationToken ct = default);
        Task<DocumentResponse?>              GetWithPaymentsAsync(int id, bool treeView = false, CancellationToken ct = default);
        Task<DocumentResponse?>              GetFullAsync(int id, bool treeView = false, CancellationToken ct = default);
        Task<DocumentResponse?>              GetByNumberAsync(string docNumber, bool treeView = false, CancellationToken ct = default);
        Task<IReadOnlyList<DocumentResponse>> GetBySupplierAsync(int supplierId, bool treeView = false, CancellationToken ct = default);
        Task<IReadOnlyList<DocumentResponse>> GetOffsetCandidatesAsync(int id, CancellationToken ct = default);
        Task<IReadOnlyList<DocumentResponse>> GetByBuyerAsync(int buyerId, bool treeView = false, CancellationToken ct = default);
        Task<IReadOnlyList<DocumentResponse>> GetByVesselAsync(int vesselId, bool treeView = false, CancellationToken ct = default);
        Task<IReadOnlyList<DocumentResponse>> GetLastAddedAsync(int days, bool treeView = false, CancellationToken ct = default);
        Task<IReadOnlyList<DocumentResponse>> GetLastUpdatedAsync(int days, bool treeView = false, CancellationToken ct = default);
        Task<IReadOnlyList<DocumentResponse>> GetByVoyageAsync(int voyageId, bool treeView = false, CancellationToken ct = default);
        Task<IReadOnlyList<DocumentResponse>> GetByTypeAsync(int docTypeId, bool treeView = false, CancellationToken ct = default);
        Task<IReadOnlyList<DocumentResponse>> GetUnpaidAsync(bool treeView = false, CancellationToken ct = default);
        Task<PagedResponse<DocumentResponse>> GetNonFinancialPagedAsync(PagedRequest request, bool treeView = false, CancellationToken ct = default);
        Task<AgingReport> GetAgingAsync(CancellationToken ct = default);
        Task<StatementReport> GetStatementAsync(int sellerId, int buyerId, DateOnly? from, DateOnly? to, CancellationToken ct = default);
        Task<PagedResponse<DocumentResponse>> GetUnpaidPagedAsync(PagedRequest request, bool treeView = false, CancellationToken ct = default);
        Task<IReadOnlyList<DocumentResponse>> GetChildrenAsync(int parentDocumentId, CancellationToken ct = default);
        Task<IReadOnlyList<DocumentResponse>> GetAllAsTreeAsync(CancellationToken ct = default);
        Task<DocumentResponse?> GetTreeByDocumentIdAsync(int documentId, CancellationToken ct = default);
        Task<IReadOnlyList<DocumentResponse>> SearchAsync(string term, bool treeView = false, CancellationToken ct = default);
        // ── Commands ─────────────────────────────────────────────────────────────
        Task<DocumentResponse> CreateAsync(CreateDocumentRequest createDto, CancellationToken ct = default);
        Task<IReadOnlyList<DocumentResponse>> CreateRangeAsync( IEnumerable<CreateDocumentRequest> commands, CancellationToken ct = default);

        Task           UpdateAsync(int documentId, UpdateDocumentRequest updateDto, CancellationToken ct = default);
        Task           LinkToParentAsync(int id, int parentDocumentId, CancellationToken ct = default);
        Task           UnlinkFromParentAsync(int id, CancellationToken ct = default);
        Task           ActivateAsync(int id, CancellationToken ct = default);
        Task           DeactivateAsync(int id, CancellationToken ct = default);
        Task           DeleteAsync(int id, CancellationToken ct = default);

        // ── Items ─────────────────────────────────────────────────────────────────
        Task<DocumentItemResponse> AddItemAsync(int documentId, string productName, decimal quantity,
                                        decimal unitPrice, string? unit = null,
                                        CancellationToken ct = default);

        Task<IReadOnlyList<DocumentItemResponse>> AddItemsRangeAsync(int documentId, IEnumerable<AddDocumentItemRequest> commands, CancellationToken ct = default);

        Task               UpdateItemAsync(int documentId, int itemId, string productName,
                                           decimal quantity, decimal unitPrice,
                                           string? unit = null, CancellationToken ct = default);
        Task               RemoveItemAsync(int documentId, int itemId, CancellationToken ct = default);


        // Expense documents of any type whose item name contains productName, oldest first.
        Task<IReadOnlyList<PriceHistoryResponse>> GetPriceHistoryAsync(string productName, DateOnly? from = null, DateOnly? to = null,
                                                                       int? supplierId = null, int? vesselId = null, CancellationToken ct = default);


        //---- Adjustments ----------------------------------------------------------
        Task<AdjustmentResponse> AddAdjustmentAsync(CreateAdjustmentRequest request, CancellationToken ct = default);
        Task<AdjustmentResponse> UpdateAdjustmentAsync(int adjustmentId, UpdateAdjustmentRequest request, CancellationToken ct = default);
        Task RemoveAdjustmentAsync(int adjustmentId, CancellationToken ct = default);

        //---Reports------------------------------------------------------------------
        Task<DocumentReport> GetFilteredDocsReportAsync(DocumentFilterOptions options, CancellationToken ct = default);
        Task<PagedResponse<DocumentResponse>> GetFilteredAssetsAsync(DocumentFilterOptions options, PagedRequest request, CancellationToken ct = default);


    }
}
