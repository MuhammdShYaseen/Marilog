namespace Marilog.Contracts.DTOs.Responses
{
    public class ShareholdingResponse
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = null!;
        public int HolderId { get; set; }
        public string HolderName { get; set; } = null!;
        public decimal Percentage { get; set; }
        public DateOnly FromDate { get; set; }
        public DateOnly? ToDate { get; set; }
        public string? Notes { get; set; }
    }
}
