namespace Marilog.Contracts.DTOs.Responses
{
    /// <summary>
    /// What a company earned in a period, all in one currency. Every line is rounded to cents,
    /// so the lines add up exactly to Total.
    /// </summary>
    public class CompanyResultResponse
    {
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = null!;
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public string CurrencyCode { get; set; } = null!;

        public List<CompanyResultVesselResponse> Vessels { get; set; } = [];     // the vessels it owns
        public List<CompanyResultFeeResponse> FeesEarned { get; set; } = [];     // the vessels it manages for others
        public CompanyResultOfficeResponse? Office { get; set; }                 // own company only

        // The part of the lines above still open today. Management fees have no document, so they are never here.
        public decimal UncollectedRevenue { get; set; }
        public decimal UnpaidExpenses { get; set; }

        public decimal Total => Vessels.Sum(v => v.Result) + FeesEarned.Sum(f => f.Fee) + (Office?.Result ?? 0m);
    }

    public class CompanyResultVesselResponse
    {
        public int VesselId { get; set; }
        public string VesselName { get; set; } = null!;
        public decimal Revenue { get; set; }
        public decimal Expense { get; set; }
        public string? ManagerName { get; set; }   // who the fee is for; null = no fee
        public decimal Fee { get; set; }
        public decimal Result => Revenue - Expense - Fee;
    }

    public class CompanyResultFeeResponse
    {
        public int VesselId { get; set; }
        public string VesselName { get; set; } = null!;
        public string OwnerName { get; set; } = null!;
        public decimal Fee { get; set; }
    }

    // Documents with no vessel.
    public class CompanyResultOfficeResponse
    {
        public decimal Revenue { get; set; }
        public decimal Expense { get; set; }
        public decimal Result => Revenue - Expense;
    }
}
