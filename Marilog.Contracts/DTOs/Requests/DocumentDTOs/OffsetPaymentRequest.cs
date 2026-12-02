namespace Marilog.Contracts.DTOs.Requests.DocumentDTOs
{
    /// <summary>Settles a document against an open opposite-direction document between the same two companies.</summary>
    public class OffsetPaymentRequest
    {
        public int OtherDocumentId { get; set; }
        public decimal Amount { get; set; }
        public DateOnly Date { get; set; }
    }
}