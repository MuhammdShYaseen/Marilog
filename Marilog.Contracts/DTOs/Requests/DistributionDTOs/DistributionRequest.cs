namespace Marilog.Contracts.DTOs.Requests.DistributionDTOs
{
    // Saves a draft. The server works out the result, the kind and the lines itself.
    public sealed class DistributionRequest
    {
        public int CompanyId { get; set; }          // never changes after the first save
        public bool IsCashCall { get; set; }        // false = a period result
        public DateOnly? PeriodFrom { get; set; }   // required unless it is a cash call
        public DateOnly? PeriodTo { get; set; }
        public DateOnly RecordDate { get; set; }    // the shareholders are taken on this date
        public int CurrencyId { get; set; }
        public decimal Amount { get; set; }
        public string? Notes { get; set; }
    }
}
