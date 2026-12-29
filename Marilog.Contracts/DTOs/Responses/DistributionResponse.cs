using Marilog.Kernel.Enums;

namespace Marilog.Contracts.DTOs.Responses
{
    public class DistributionResponse
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = null!;
        public DistributionKind Kind { get; set; }
        public DistributionStatus Status { get; set; }
        public DateOnly? PeriodFrom { get; set; }
        public DateOnly? PeriodTo { get; set; }
        public DateOnly RecordDate { get; set; }
        public int CurrencyId { get; set; }
        public string CurrencyCode { get; set; } = null!;
        public decimal PeriodResult { get; set; }
        public decimal RetainedBefore { get; set; }
        public decimal ProposedAmount { get; set; }
        public decimal Amount { get; set; }
        public string? Notes { get; set; }
        public List<DistributionLineResponse> Lines { get; set; } = [];

        // Approved period results, details only: the same period worked out again today.
        // Different from PeriodResult = documents or exchange rates changed after approval.
        public decimal? PeriodResultNow { get; set; }

        public decimal Paid => Lines.Sum(l => l.Paid);
    }

    public class DistributionLineResponse
    {
        public int Id { get; set; }
        public int HolderId { get; set; }
        public string HolderName { get; set; } = null!;
        public decimal Percentage { get; set; }
        public decimal Amount { get; set; }
        public int? DocumentId { get; set; }
        public string? DocNumber { get; set; }
        public decimal Paid { get; set; }
    }

    /// <summary>A period result before it is saved: how it was reached, what is proposed, and who shares it.</summary>
    public class DistributionPreviewResponse
    {
        public CompanyResultResponse Result { get; set; } = null!;
        public decimal RetainedBefore { get; set; }
        public DistributionKind Kind { get; set; }
        public decimal ProposedAmount { get; set; }
        public List<DistributionHolderResponse> Holders { get; set; } = [];
        public List<string> Warnings { get; set; } = [];   // to read before saving; none of them stops the run
    }

    public class DistributionHolderResponse
    {
        public int HolderId { get; set; }
        public string HolderName { get; set; } = null!;
        public decimal Percentage { get; set; }
    }
}
