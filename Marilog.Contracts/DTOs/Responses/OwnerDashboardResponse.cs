using Marilog.Kernel.Enums;

namespace Marilog.Contracts.DTOs.Responses
{
    // Everything the owner page shows, except vessel positions. All amounts are in CurrencyCode (USD).
    public class OwnerDashboardResponse
    {
        public DateTime AsOf { get; set; }
        public string CurrencyCode { get; set; } = string.Empty;

        public OwnerBalanceResponse OwedToUs { get; set; } = new();
        public OwnerBalanceResponse WeOwe { get; set; } = new();

        // The 1st of this month to today, and the same days of last month
        public OwnerPeriodResponse ThisPeriod { get; set; } = new();
        public OwnerPeriodResponse PreviousPeriod { get; set; } = new();

        public List<OwnerAttentionResponse> Attention { get; set; } = new();
        public List<OwnerVesselResponse> Vessels { get; set; } = new();
    }

    public class OwnerBalanceResponse
    {
        public decimal Total { get; set; }
        public decimal Overdue { get; set; }
        public int OverdueCount { get; set; }
        public decimal DueWithin30 { get; set; }

        // Largest balance first
        public List<OwnerCompanyBalanceResponse> Companies { get; set; } = new();
    }

    public class OwnerCompanyBalanceResponse
    {
        public int CompanyId { get; set; }   // 0 = documents with no company
        public string CompanyName { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public decimal Overdue { get; set; }
    }

    // The month's figures of one vessel
    public class OwnerMonthResponse
    {
        public OwnerPeriodResponse ThisPeriod { get; set; } = new();
        public OwnerPeriodResponse PreviousPeriod { get; set; } = new();
    }

    public class OwnerPeriodResponse
    {
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }

        // Invoices by their own date, paid or not
        public decimal Revenue { get; set; }
        public decimal Expenses { get; set; }
        public decimal Profit { get; set; }

        // Money that moved in the period, whatever the date of its invoice
        public decimal Received { get; set; }
        public decimal Paid { get; set; }
    }

    public class OwnerAttentionResponse
    {
        public OwnerAttentionKind Kind { get; set; }
        public int Count { get; set; }
        public decimal? Amount { get; set; }   // null = the line has no amount
    }

    public class OwnerVesselResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? IMONumber { get; set; }
        public int ExpiredCertificates { get; set; }
        public int ExpiringCertificates { get; set; }

        // The voyage under way; null = none
        public int? VoyageId { get; set; }
        public string? VoyageNumber { get; set; }
        public string? DeparturePortName { get; set; }
        public string? ArrivalPortName { get; set; }
    }
}