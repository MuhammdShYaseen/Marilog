using Marilog.Kernel.Enums;

namespace Marilog.Contracts.DTOs.Requests.ManagementAgreementDTOs
{
    // Create and edit. The vessel of an existing agreement never changes.
    public sealed class ManagementAgreementRequest
    {
        public int VesselId { get; set; }
        public int ManagerId { get; set; }
        public FeeBasis FeeBasis { get; set; }
        public decimal Amount { get; set; }      // money for the fixed bases, a percentage for the others
        public int? CurrencyId { get; set; }     // required for the fixed bases
        public DateOnly FromDate { get; set; }
        public DateOnly? ToDate { get; set; }
        public string? Notes { get; set; }
    }
}
