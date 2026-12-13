using Marilog.Kernel.Enums;

namespace Marilog.Contracts.DTOs.Responses
{
    // ── List row ────────────────────────────────────────────────────────────────
    public class DocumentGroupResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DocumentCount { get; set; }          // every document in the group, children included
        public decimal Net { get; set; }                // in base currency: + they owe us, − we owe
        public string BaseCurrencyCode { get; set; } = string.Empty;
    }

    // ── Details: the documents and what is owed each way ───────────────────────
    public class DocumentGroupDetailResponse : DocumentGroupResponse
    {
        public List<DocumentGroupItemResponse> Documents { get; set; } = [];
        public DocumentGroupBalance Total { get; set; } = new();                        // base currency
        public List<DocumentGroupCurrencyBalance> ByCurrency { get; set; } = [];         // each currency as is
        public List<DocumentGroupCounterpartyBalance> ByCounterparty { get; set; } = []; // base currency
    }

    public class DocumentGroupItemResponse
    {
        public int DocumentId { get; set; }
        public string DocNumber { get; set; } = string.Empty;
        public string? DocTypeName { get; set; }
        public DateOnly DocDate { get; set; }
        public FinancialSide Side { get; set; }
        public bool IsActive { get; set; }
        public string CurrencyCode { get; set; } = string.Empty;
        public decimal NetAmount { get; set; }          // total + adjustments
        public decimal Paid { get; set; }
        public decimal Remaining { get; set; }
        public string? CounterpartyName { get; set; }   // the buyer on what's owed to us, the supplier on what we owe

        // Top-level: holds the group itself. Child: in the group through its parent.
        public int? ParentDocumentId { get; set; }
        public string? ParentDocNumber { get; set; }
        public bool IsTopLevel => ParentDocumentId is null;

        // Inactive and non-financial documents are listed but not counted.
        public bool IsCounted { get; set; }
    }

    // Owed to us = Revenue + Asset Sale. We owe = Expense + Asset Purchase.
    public class DocumentGroupBalance
    {
        public decimal OwedToUs { get; set; }
        public decimal Received { get; set; }
        public decimal WeOwe { get; set; }
        public decimal Paid { get; set; }

        public decimal ReceivableRemaining => OwedToUs - Received;
        public decimal PayableRemaining => WeOwe - Paid;
        public decimal Net => ReceivableRemaining - PayableRemaining;   // + they owe us, − we owe
    }

    public class DocumentGroupCurrencyBalance
    {
        public string CurrencyCode { get; set; } = string.Empty;
        public DocumentGroupBalance Balance { get; set; } = new();
    }

    public class DocumentGroupCounterpartyBalance
    {
        public int? CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public DocumentGroupBalance Balance { get; set; } = new();
    }

    // ── Which group a document is in (directly, or through its top-level document) ──
    public class DocumentGroupMembershipResponse
    {
        public int? GroupId { get; set; }               // null: not in any group
        public string? GroupName { get; set; }
        public int? ViaDocumentId { get; set; }         // set when the document is in the group through its top-level document
        public string? ViaDocNumber { get; set; }
    }
}