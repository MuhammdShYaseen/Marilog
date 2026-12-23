using Marilog.Contracts.DTOs.Requests.DocumentDTOs;
using Marilog.Contracts.DTOs.Requests.SwiftTransferDTOs;

namespace Marilog.Web.UI.Services.Interfaces
{
    /// <summary>askInbox: after saving, offers to register the record in the inbox or link it to an existing entry.</summary>
    public interface IRecordCreator
    {
        Task<int?> CreateDocumentAsync(CreateDocumentRequest? prefill = null, bool askInbox = false, CancellationToken ct = default);
        Task<int?> CreateSwiftTransferAsync(CreateSwiftTransferRequest? prefill = null, bool askInbox = false, CancellationToken ct = default);
        Task<int?> CreatePaymentAsync(int documentId, CancellationToken ct = default);
        Task<int?> CreateAdjustmentAsync(int documentId, CancellationToken ct = default);
        Task<int?> CreateContractAsync(bool askInbox = false, CancellationToken ct = default);
    }
}