using Marilog.Kernel.Enums;
using Marilog.Kernel.Rules;

namespace Marilog.Contracts.DTOs.Responses
{
    public class DocumentResponse
    {
        public int Id { get; set; }
        public string DocNumber { get; set; } = null!;
        public int DocTypeId { get; set; }
        public string? DocTypeName { get; set; } = string.Empty;
        public DateOnly DocDate { get; set; }

        public int? SupplierId { get; set; }
        public string? SupplierName { get; set; }
        public int? BuyerId { get; set; }
        public string? BuyerName { get; set; }
        public int? VesselId { get; set; }
        public string? VesselName { get; set; }
        public int? PortId { get; set; }
        public string? PortName { get; set; }
        public int CurrencyId { get; set; }
        public string CurrencyCode { get; set; } = string.Empty;

        public decimal TotalAmount { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal RemainingBalance { get; set; }
        public bool IsFullyPaid { get; set; }
        /// <summary>The only place this rule lives. Built on IsFullyPaid so it always agrees with the domain guards.</summary>
        public DocumentPaymentStatus PaymentStatus =>
            IsFullyPaid ? DocumentPaymentStatus.Paid
            : TotalPaid > 0 ? DocumentPaymentStatus.PartiallyPaid
            : DocumentPaymentStatus.Unpaid;
        public string? Reference { get; set; }
        public int? ParentDocumentId { get; set; }
        public bool IsActive { get; set; }

        public List<DocumentItemResponse> Items { get; set; } = new List<DocumentItemResponse>();
        public List<PaymentResponse> Payments { get; set; } = new List<PaymentResponse>();
        public decimal? PaidAmount { get;  set; }
        public decimal Remaining { get;  set; }
        public decimal TotalItemsAmount {  get; set; }
        public bool Is_TotalAmount_Equal_TotalItemsAmount {  get; set; }
        public decimal TotalAmount_Minus_TotalItemsAmount { get; set; }
        public decimal TotalAmountBase { get; set; }
        public decimal PaidAmountBase { get; set; }
        public decimal RemainingBase { get; set; }


        public decimal AdjustmentsTotal { get; set; }
        public decimal NetAmount { get; set; }
        public decimal NetAmountBase { get; set; }
        public List<AdjustmentResponse> Adjustments { get; set; } = new();


        public string CurrencyCodeBase { get; set; } = string.Empty;
        public string CurrencyNameBase { get; set; } = string.Empty;
        public FinancialSide Side { get; set; }


        /// <summary>عمق الـ node في الشجرة — الجذر = 0</summary>
        public int Depth { get; set; }

        /// <summary>الأبناء المباشرون لهذا المستند</summary>
        public List<DocumentResponse> Children { get; set; } = [];

        /// <summary>هل عنده أبناء</summary>
        public bool HasChildren => Children.Count > 0;

        public int? VoyageId { get; set; }
        public string? VoyageNumber { get; set; }
        public string? VoyageSummary { get; set; }
        public DateOnly? DocDue { get; set; }

        /// <summary>DocDue, or 30 days after DocDate when it is empty. Computed only, never saved.</summary>
        public DateOnly EffectiveDue => DocumentDueRules.EffectiveDue(DocDate, DocDue);
    }
}
