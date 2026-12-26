namespace Marilog.Contracts.DTOs.Reports.DocumentReports
{
    // Open balances as of today, split by how late they are. Base currency. No filters.
    // Documents with no due date are due 30 days after their document date.
    public class AgingReport
    {
        public DateOnly AsOf { get; set; }
        public string BaseCurrencyCode { get; set; } = string.Empty;

        public IReadOnlyList<AgingRow> Expenses { get; set; } = [];   // expense docs, by supplier
        public IReadOnlyList<AgingRow> Revenues { get; set; } = [];   // revenue docs, by buyer
    }

    // One company's open balance.
    public class AgingRow
    {
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;

        // The other side of these documents (the buyer of expenses / the seller of revenues),
        // when there is only one. Used to open the statement between the two directly.
        public int? OtherPartyId { get; set; }
        public decimal NotDue { get; set; }      // due today or later
        public decimal Days1To30 { get; set; }
        public decimal Days31To60 { get; set; }
        public decimal Days61To90 { get; set; }
        public decimal Over90 { get; set; }

        public decimal DueWithin30 { get; set; } // part of NotDue: due from today to 30 days ahead, not added to Total
        public int OverdueCount { get; set; }    // documents past due

        public decimal Total => NotDue + Days1To30 + Days31To60 + Days61To90 + Over90;
    }
}