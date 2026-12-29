using Marilog.Domain.Common;
using Marilog.Kernel.Rules;

namespace Marilog.Domain.Entities.SystemEntities
{
    /// <summary>
    /// A direct share in a company, from one date to another. The holder is a Company record too
    /// (a company, a person, a government...). Rows are kept after they end: they are the history.
    /// That a company's rows total 100% needs all of them, so ShareholdingService checks it.
    /// </summary>
    public class Shareholding : Entity
    {
        public const int NotesMaxLength = 500;

        public int CompanyId { get; private set; }
        public Company Company { get; private set; } = null!;
        public int HolderId { get; private set; }
        public Company Holder { get; private set; } = null!;
        public decimal Percentage { get; private set; }
        public DateOnly FromDate { get; private set; }
        public DateOnly? ToDate { get; private set; }   // null = still holding
        public string? Notes { get; private set; }

        private Shareholding() { }

        public static Shareholding Create(int companyId, int holderId, decimal percentage,
            DateOnly fromDate, DateOnly? toDate = null, string? notes = null)
        {
            if (companyId <= 0) throw new ArgumentException("Invalid CompanyId.");

            var shareholding = new Shareholding { CompanyId = companyId };
            shareholding.Set(holderId, percentage, fromDate, toDate, notes);
            return shareholding;
        }

        public void Update(int holderId, decimal percentage, DateOnly fromDate, DateOnly? toDate, string? notes)
        {
            Set(holderId, percentage, fromDate, toDate, notes);
            Touch();
        }

        public bool IsHeldOn(DateOnly date) => ToHolding().Covers(date);

        public ShareholdingRules.Holding ToHolding() => new(HolderId, Percentage, FromDate, ToDate);

        private void Set(int holderId, decimal percentage, DateOnly fromDate, DateOnly? toDate, string? notes)
        {
            if (holderId <= 0) throw new ArgumentException("Choose a shareholder.");
            if (holderId == CompanyId) throw new ArgumentException("A company can't be its own shareholder.");
            if (ShareholdingRules.FindRowProblem(percentage, fromDate, toDate) is { } problem)
                throw new ArgumentException(problem);

            notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            if (notes?.Length > NotesMaxLength)
                throw new ArgumentException($"Notes can't be longer than {NotesMaxLength} characters.");

            HolderId = holderId;
            Percentage = percentage;
            FromDate = fromDate;
            ToDate = toDate;
            Notes = notes;
        }
    }
}
