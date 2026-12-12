

using Marilog.Kernel.Enums;

namespace Marilog.Contracts.DTOs.Requests.DocumentDTOs
{
    public class UpdatePaymentRequest
    {
        public int? SwiftTransferId { get; set; }
        public decimal PaidAmount { get; set; }

        // Amount taken from the SWIFT, in the SWIFT's currency. Only used when the SWIFT and the document
        // are in different currencies; leave null to convert PaidAmount with Marilog's exchange rates.
        public decimal? SwiftAmount { get; set; }
        public DateOnly PaymentDate { get; set; }
        public PaymentMethod Method { get; set; }
        public string? Discreption { get; set; }
    }
}
