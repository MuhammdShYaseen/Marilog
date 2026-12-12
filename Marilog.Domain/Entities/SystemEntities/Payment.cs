using Marilog.Domain.Common;
using Marilog.Kernel.Enums;

namespace Marilog.Domain.Entities.SystemEntities
{
    public class Payment : Entity
    {
        //public int Id { get; private set; }
        public int DocumentId { get; private set; }
        public Document Document { get; private set; } = null!;
        public int? SwiftTransferId { get; private set; }
        public SwiftTransfer SwiftTransfer { get; private set; } = null!;
        public string? Discreption { get; private set; }

#if false
                public int? CreditBalanceId { get; private set; }
                public CreditBalance CreditBalance { get; private set; } = null!;
#endif


        // In the document's currency — what settles the invoice.
        public decimal PaidAmount { get; private set; }

        // In the SWIFT's currency — what this payment takes from the SWIFT.
        // Set only when the payment is funded by a SWIFT; equals PaidAmount when both currencies are the same.
        public decimal? SwiftAmount { get; private set; }

        public DateOnly PaymentDate { get; private set; }
        public PaymentMethod PaymentMethod { get; private set; }

        // An offset is two payments (one on each document) sharing this key; null for every other payment.
        public Guid? OffsetKey { get; private set; }

        private Payment() { }
        internal static Payment Create(int documentId, PaymentMethod method, int? swiftTransferId,
            decimal paidAmount, DateOnly paymentDate, string? discreption, Guid? offsetKey = null, decimal? swiftAmount = null)
        {
            if (paidAmount <= 0) throw new ArgumentException("PaidAmount must be positive.");

            return new Payment
            {
                DocumentId = documentId,
                SwiftTransferId = swiftTransferId,
                PaidAmount = paidAmount,
                SwiftAmount = CheckSwiftAmount(swiftTransferId, swiftAmount),
                PaymentDate = paymentDate,
                PaymentMethod = method,
                Discreption = discreption,
                OffsetKey = offsetKey
            };
        }

        internal void Update(int? swiftTransferId, PaymentMethod method, decimal paidAmount, DateOnly paymentDate, string? discreption, decimal? swiftAmount = null)
        {


            if (paidAmount <= 0)
                throw new ArgumentException("PaidAmount must be positive.");

            SwiftAmount = CheckSwiftAmount(swiftTransferId, swiftAmount);
            SwiftTransferId = swiftTransferId;
            PaidAmount = paidAmount;
            PaymentDate = paymentDate;
            PaymentMethod = method;
            Discreption = discreption;
        }

        // A SWIFT-funded payment must say how much it takes from the SWIFT; any other payment takes nothing.
        private static decimal? CheckSwiftAmount(int? swiftTransferId, decimal? swiftAmount)
        {
            if (swiftTransferId is null) return null;

            if (swiftAmount is null || swiftAmount <= 0)
                throw new ArgumentException("SwiftAmount must be positive for a payment funded by a SWIFT transfer.");

            return swiftAmount;
        }
    }
}