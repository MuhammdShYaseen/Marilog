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


        public decimal PaidAmount { get; private set; }
        public DateOnly PaymentDate { get; private set; }
        public PaymentMethod PaymentMethod { get; private set; }

        // An offset is two payments (one on each document) sharing this key; null for every other payment.
        public Guid? OffsetKey { get; private set; }

        private Payment() { }
        internal static Payment Create(int documentId, PaymentMethod method, int? swiftTransferId,
            decimal paidAmount, DateOnly paymentDate, string? discreption, Guid? offsetKey = null)
        {
            if (paidAmount <= 0) throw new ArgumentException("PaidAmount must be positive.");

            return new Payment
            {
                DocumentId = documentId,
                SwiftTransferId = swiftTransferId,
                PaidAmount = paidAmount,
                PaymentDate = paymentDate,
                PaymentMethod = method,
                Discreption = discreption,
                OffsetKey = offsetKey
            };
        }

        internal void Update(int? swiftTransferId, PaymentMethod method, decimal paidAmount, DateOnly paymentDate, string? discreption)
        {


            if (paidAmount <= 0)
                throw new ArgumentException("PaidAmount must be positive.");

            SwiftTransferId = swiftTransferId;
            PaidAmount = paidAmount;
            PaymentDate = paymentDate;
            PaymentMethod = method;
            Discreption = discreption;
        }


    }
}