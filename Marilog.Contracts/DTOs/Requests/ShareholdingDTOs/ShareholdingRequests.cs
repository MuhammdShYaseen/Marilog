namespace Marilog.Contracts.DTOs.Requests.ShareholdingDTOs
{
    // Several rows change together, because the company's total must be 100% after the save.
    public sealed class SaveShareholdingsRequest
    {
        public List<ShareholdingRowRequest> Rows { get; set; } = [];   // new and changed rows; the others stay
        public List<int> DeletedIds { get; set; } = [];
    }

    public sealed class ShareholdingRowRequest
    {
        public int? Id { get; set; }   // null = a new row
        public int HolderId { get; set; }
        public decimal Percentage { get; set; }
        public DateOnly FromDate { get; set; }
        public DateOnly? ToDate { get; set; }
        public string? Notes { get; set; }
    }

    // Percentage: how much of the company changes hands, e.g. 10 = from 60% to 50%.
    // Date: the first day the buyer holds it.
    public sealed class TransferSharesRequest
    {
        public int FromHolderId { get; set; }
        public int ToHolderId { get; set; }
        public decimal Percentage { get; set; }
        public DateOnly Date { get; set; }
        public string? Notes { get; set; }
    }
}
