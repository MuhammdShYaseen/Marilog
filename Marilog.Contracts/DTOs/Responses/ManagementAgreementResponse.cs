using Marilog.Kernel.Enums;

namespace Marilog.Contracts.DTOs.Responses
{
    public class ManagementAgreementResponse
    {
        public int Id { get; set; }
        public int VesselId { get; set; }
        public string VesselName { get; set; } = null!;
        public int ManagerId { get; set; }
        public string ManagerName { get; set; } = null!;
        public FeeBasis FeeBasis { get; set; }
        public decimal Amount { get; set; }
        public int? CurrencyId { get; set; }
        public string? CurrencyCode { get; set; }
        public DateOnly FromDate { get; set; }
        public DateOnly? ToDate { get; set; }
        public string? Notes { get; set; }
    }
}
