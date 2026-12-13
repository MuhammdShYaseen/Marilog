using Marilog.Domain.Common;
using Marilog.Domain.Events;
using Marilog.Kernel.Enums;

namespace Marilog.Domain.Entities.SystemEntities
{
    public class Document : Entity
    {
        public string DocNumber { get; private set; } = null!;
        public int DocTypeId { get; private set; }
        public DocumentType DocType { get; private set; } = null!;
        public FinancialSide Side { get; private set; } = 0;
        public DateOnly DocDate { get; private set; }
        public DateOnly? DocDue {  get; private set; }
        public int? SupplierId { get; private set; }
        public Company? Supplier { get; private set; }
        public int? BuyerId { get; private set; }
        public Company? Buyer { get; private set; }
        public int? VesselId { get; private set; }
        public Vessel? Vessel { get; private set; }
        public int? PortId { get; private set; }
        public Port? Port { get; private set; }

        public int CurrencyId { get; private set; }
        public Currency Currency { get; private set; } = null!;

        public decimal TotalAmount { get; private set; }

        public string? Reference { get; private set; }
        [AuditIgnore]
        public string SearchVector { get; private set; } = string.Empty;

        // ── Parent reference only — no navigation ownership ──────────────────────
        public int? ParentDocumentId { get; private set; }


        // ── Group — held by a top-level document only; its children follow it ─────
        public int? DocumentGroupId { get; private set; }
        public DocumentGroup? DocumentGroup { get; private set; }

        private readonly List<DocumentItem> _items = new();
        private readonly List<Payment> _payments = new();
        private readonly List<DocumentAdjustment> _adjustments = new();
        public IReadOnlyCollection<DocumentItem> Items => _items.AsReadOnly();
        public IReadOnlyCollection<Payment> Payments => _payments.AsReadOnly();
        public IReadOnlyCollection<DocumentAdjustment> Adjustments => _adjustments.AsReadOnly();
        public int? VoyageId { get; private set; }
        public Voyage? Voyage { get; private set; }
        private Document() { }

        // ── Factory ──────────────────────────────────────────────────────────────
        public static Document Create(
            string docNumber,
            int docTypeId,
            FinancialSide side,
            DateOnly docDate,
            int currencyId,
            decimal totalAmount,
            int? voyageId,
            int? supplierId = null,
            int? buyerId = null,
            int? vesselId = null,
            int? portId = null,
            int? parentDocumentId = null,
            string? reference = null,
            DateOnly? docDue = null
            )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(docNumber);
            if (docTypeId <= 0) throw new ArgumentException("Invalid DocTypeId.");
            if (currencyId <= 0) throw new ArgumentException("Invalid CurrencyId.");
            if (totalAmount < 0) throw new ArgumentException("TotalAmount cannot be negative.");

            var document = new Document
            {
                DocNumber = docNumber,
                DocTypeId = docTypeId,
                DocDate = docDate,
                CurrencyId = currencyId,
                TotalAmount = totalAmount,
                SupplierId = supplierId,
                BuyerId = buyerId,
                VesselId = vesselId,
                PortId = portId,
                VoyageId = voyageId,
                ParentDocumentId = parentDocumentId,
                Reference = reference,
                Side = side,
                DocDue = docDue,
            };
            

            return document;
        }

        // ── Update ───────────────────────────────────────────────────────────────
        public void Update(
            int docTypeId,
            FinancialSide side,
            string docNumber,
            DateOnly docDate,
            int currencyId,
            decimal totalAmount,
            int? voyageId,
            int? parentDocumentId,
            int? supplierId = null,
            int? buyerId = null,
            int? vesselId = null,
            int? portId = null,
            string? reference = null,
            DateOnly? docDue = null)
        {
            if (docTypeId <= 0) throw new ArgumentException("Invalid DocTypeId.");
            if (currencyId <= 0) throw new ArgumentException("Invalid CurrencyId.");
            if (totalAmount < 0) throw new ArgumentException("TotalAmount cannot be negative.");

            if (_payments.Count > 0 && currencyId != CurrencyId)
                throw new InvalidOperationException("Cannot change the currency of a document that has payments.");

            if (totalAmount + AdjustmentsTotal < TotalPaid) throw new InvalidOperationException( "New total is lower than the already paid amount.");
            if (string.IsNullOrEmpty(docNumber))
            {
                throw new ArgumentException("Invalid doc number");
            }
            DocTypeId = docTypeId;
            DocDate = docDate;
            CurrencyId = currencyId;
            TotalAmount = totalAmount;
            SupplierId = supplierId;
            BuyerId = buyerId;
            VesselId = vesselId;
            PortId = portId;
            Reference = reference;
            ParentDocumentId = parentDocumentId;
            if (parentDocumentId is not null)
                DocumentGroupId = null;   // a child follows its parent's group
            DocNumber = docNumber;
            Side = side;
            VoyageId = voyageId;
            DocDue = docDue;
            Touch();
           
        }

        public void RebuildSearchVector(string? supplierName, string? buyerName,
                                        string? vesselName, string? currencyCode,
                                        string? totalAmount, string? port,
                                        string? reference, string? docType, string? side, string? dueDate)
        {
            var parts = new[]
            {
                DocNumber,
                supplierName,
                buyerName,
                vesselName,
                currencyCode,
                DocDate.ToString("yyyy-MM-dd"),
                DocDate.Year.ToString(),
                totalAmount,
                port,
                reference,
                docType,
                side,
                dueDate
             };

            SearchVector = string.Join(" | ", parts
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p!.Trim().ToLowerInvariant()))
                .ToLowerInvariant();
        }

        // ── Parent linking ────────────────────────────────────────────────────────
        public void LinkToParent(int parentDocumentId)
        {
            if (parentDocumentId == Id)
                throw new InvalidOperationException("Document cannot be its own parent.");
            ParentDocumentId = parentDocumentId;
            DocumentGroupId = null;   // a child follows its parent's group
            Touch();
        }

        // groupId: the group the document was in through its parent — it stays there as a top-level document.
        public void UnlinkFromParent(int? groupId = null)
        {
            ParentDocumentId = null;
            DocumentGroupId = groupId;
            Touch();
        }

        // ── Group ────────────────────────────────────────────────────────────────
        // Only a top-level document holds a group; its children follow it.
        public void AddToGroup(int groupId)
        {
            if (groupId <= 0) throw new ArgumentException("Invalid DocumentGroupId.");

            if (ParentDocumentId is not null)
                throw new InvalidOperationException(
                    $"Document {DocNumber} has a parent document — add its top-level document to the group instead.");

            if (DocumentGroupId is not null && DocumentGroupId != groupId)
                throw new InvalidOperationException(
                    $"Document {DocNumber} is already in another group. Remove it from that group first.");

            DocumentGroupId = groupId;
            Touch();
        }

        public void RemoveFromGroup()
        {
            DocumentGroupId = null;
            Touch();
        }

        // ── Items ────────────────────────────────────────────────────────────────
        public DocumentItem AddItem(string productName, decimal quantity,
            decimal unitPrice, string? unit = null)
        {
            var item = DocumentItem.Create(Id, productName, quantity, unitPrice, unit);
            _items.Add(item);
            Touch();
            return item;
        }

        public void UpdateItem(int itemId, string productName, decimal quantity,
            decimal unitPrice, string? unit = null)
        {
            var item = _items.FirstOrDefault(x => x.Id == itemId)
                ?? throw new InvalidOperationException($"Item {itemId} not found.");
            item.Update(productName, quantity, unitPrice, unit);
            Touch();
        }

        public void RemoveItem(int itemId)
        {
            var item = _items.FirstOrDefault(x => x.Id == itemId)
                ?? throw new InvalidOperationException($"Item {itemId} not found.");
            _items.Remove(item);
            Touch();
        }


        // ── Adjustments ──────────────────────────────────────────────────────────
        public DocumentAdjustment AddAdjustment(decimal amount, DateOnly adjustmentDate,
            string? reason = null)
        {
            if (amount == 0)
                throw new ArgumentException("Adjustment amount cannot be zero.");

            if (NetAmount + amount < TotalPaid)
                throw new InvalidOperationException(
                    "Adjustment would make document amount lower than the already paid amount.");

            var adjustment = DocumentAdjustment.Create(Id, amount, adjustmentDate, reason);
            _adjustments.Add(adjustment);
            Touch();

            if (IsFullyPaid)
                AddDomainEvent(new DocumentFullyPaidEvent(Id));

            return adjustment;
        }

        public void UpdateAdjustment(int adjustmentId, decimal amount,
            DateOnly adjustmentDate, string? reason = null)
        {
            var adjustment = _adjustments.FirstOrDefault(x => x.Id == adjustmentId)
                ?? throw new InvalidOperationException($"Adjustment {adjustmentId} not found.");

            var othersTotal = _adjustments.Where(x => x.Id != adjustmentId).Sum(x => x.Amount);
            if (TotalAmount + othersTotal + amount < TotalPaid)
                throw new InvalidOperationException(
                    "Adjustment would make document amount lower than the already paid amount.");

            adjustment.Update(amount, adjustmentDate, reason);
            Touch();

            if (IsFullyPaid)
                AddDomainEvent(new DocumentFullyPaidEvent(Id));
        }

        public void RemoveAdjustment(int adjustmentId)
        {
            var adjustment = _adjustments.FirstOrDefault(x => x.Id == adjustmentId)
                ?? throw new InvalidOperationException($"Adjustment {adjustmentId} not found.");

            if (NetAmount - adjustment.Amount < TotalPaid)
                throw new InvalidOperationException(
                    "Removing this adjustment would make document amount lower than the already paid amount.");

            _adjustments.Remove(adjustment);
            Touch();
        }

        // ── Payments ─────────────────────────────────────────────────────────────
        public Payment AddPayment(int? swiftTransferId, PaymentMethod method, decimal paidAmount, DateOnly paymentDate, string? discreption, Guid? offsetKey = null, decimal? swiftAmount = null)
        {
            if (paidAmount <= 0)
                throw new ArgumentException("PaidAmount must be positive.");
            if (RemainingBalance < paidAmount)
                throw new InvalidOperationException("PaidAmount exceeds remaining balance.");

            if (Side == FinancialSide.None)
                throw new InvalidOperationException("Cann't pay for Document with Financial Side is NONE");

            var payment = Payment.Create(Id, method, swiftTransferId, paidAmount, paymentDate, discreption, offsetKey, swiftAmount);
            _payments.Add(payment);
            Touch();

            if (IsFullyPaid)
                AddDomainEvent(new DocumentFullyPaidEvent(Id));

            return payment;
        }

        public void UpdatePayment(int paymentId, PaymentMethod method, int? swiftTransferId, decimal paidAmount, DateOnly paymentDate, string? discreption, decimal? swiftAmount = null)
        {
            var payment = _payments
                .FirstOrDefault(x => x.Id == paymentId)
                ?? throw new InvalidOperationException($"Payment '{paymentId}' not found.");

            if (paidAmount <= 0)
                throw new ArgumentException("PaidAmount must be positive.");

            if (Side == FinancialSide.None)
                throw new InvalidOperationException("Cann't pay for Document with Financial Side is NONE");

            var otherPaymentsTotal = _payments
                .Where(x => x.Id != paymentId)
                .Sum(x => x.PaidAmount);

            if (otherPaymentsTotal + paidAmount > NetAmount)
                throw new InvalidOperationException(
                    "PaidAmount exceeds remaining balance.");

            payment.Update(
                swiftTransferId,
                method,
                paidAmount,
                paymentDate,
                discreption,
                swiftAmount);

            Touch();

            if (IsFullyPaid)
                AddDomainEvent(new DocumentFullyPaidEvent(Id));
        }
        public void RemovePayment(int paymentId)
        {
            var payment = _payments.FirstOrDefault(x => x.Id == paymentId)
                ?? throw new InvalidOperationException($"Payment {paymentId} not found.");
            _payments.Remove(payment);
            Touch();
        }
        // ── Email — raises Domain Event; handler persists Email aggregate ─────────
        /// <summary>
        /// Logs an email exchange as part of the procurement audit trail.
        /// Participants must include exactly one From and at least one To.
        /// Does NOT own the Email entity — persistence is handled by the event handler.
        /// </summary>
       

        //----voyage linked-------------
        public void LinkToVoyage(int voyageId)
        {
            if (voyageId <= 0) throw new ArgumentException("Invalid VoyageId.");
            VoyageId = voyageId;
            Touch();
        }
        public void UnlinkFromVoyage()
        {
            VoyageId = null;
            Touch();
        }

        // ── Computed ─────────────────────────────────────────────────────────────
        public decimal TotalPaid => _payments.Sum(p => p.PaidAmount);
        public decimal AdjustmentsTotal => _adjustments.Sum(a => a.Amount);
        public decimal NetAmount => TotalAmount + AdjustmentsTotal;
        public decimal RemainingBalance => NetAmount - TotalPaid;
        public bool IsFullyPaid => RemainingBalance <= 0;

    }
}