using Marilog.Domain.Common;
using Marilog.Kernel.Enums;
using Marilog.Kernel.Rules;

namespace Marilog.Domain.Entities.SystemEntities
{
    /// <summary>
    /// One company's period result, or a cash call, split among its direct shareholders on the record date.
    /// The figures are a snapshot. A draft can be saved again; approving it makes one document per line,
    /// paid like any other document. An approved run is never edited, only cancelled.
    /// </summary>
    public class Distribution : Entity
    {
        public const int NotesMaxLength = 1000;

        public int CompanyId { get; private set; }
        public Company Company { get; private set; } = null!;
        public DistributionKind Kind { get; private set; }
        public DateOnly? PeriodFrom { get; private set; }   // null for a cash call
        public DateOnly? PeriodTo { get; private set; }
        public DateOnly RecordDate { get; private set; }
        public int CurrencyId { get; private set; }
        public Currency Currency { get; private set; } = null!;

        public decimal PeriodResult { get; private set; }
        public decimal RetainedBefore { get; private set; }
        public decimal UncollectedRevenue { get; private set; }   // counted in the balance but not paid by the customers yet
        public decimal ProposedAmount { get; private set; }
        public decimal Amount { get; private set; }

        public DistributionStatus Status { get; private set; } = DistributionStatus.Draft;
        public string? Notes { get; private set; }

        private readonly List<DistributionLine> _lines = new();
        public IReadOnlyCollection<DistributionLine> Lines => _lines.AsReadOnly();

        private Distribution() { }

        public static Distribution Create(int companyId)
        {
            if (companyId <= 0) throw new ArgumentException("Choose the company.");
            return new Distribution { CompanyId = companyId };
        }

        public void SetResult(DistributionKind kind, DateOnly periodFrom, DateOnly periodTo, DateOnly recordDate, int currencyId,
            decimal periodResult, decimal retainedBefore, decimal uncollectedRevenue, decimal proposedAmount, decimal amount, string? notes)
        {
            if (kind is not (DistributionKind.Profit or DistributionKind.LossAllocation))
                throw new ArgumentException("Invalid kind.");
            if (periodTo < periodFrom) throw new ArgumentException("The end of the period can't be before its start.");
            if (amount < 0) throw new ArgumentException("The amount can't be negative.");
            if (amount > proposedAmount)
                throw new ArgumentException($"The amount can't be more than the proposed {proposedAmount:N2}.");

            Set(kind, periodFrom, periodTo, recordDate, currencyId, periodResult, retainedBefore, uncollectedRevenue, proposedAmount, amount, notes);
        }

        public void SetCashCall(DateOnly recordDate, int currencyId, decimal amount, string? notes)
        {
            if (amount <= 0) throw new ArgumentException("The amount must be more than 0.");
            Set(DistributionKind.CashCall, null, null, recordDate, currencyId, 0m, 0m, 0m, amount, amount, notes);
        }

        /// <summary>The lines follow the amount: nothing to share out = no lines.</summary>
        public void SplitAmong(IReadOnlyCollection<(int HolderId, decimal Percentage)> holders)
        {
            EnsureDraft();
            _lines.Clear();
            if (Amount == 0) return;

            _lines.AddRange(DistributionRules.Split(Amount, holders)
                .Select(p => DistributionLine.Create(p.HolderId, p.Percentage, p.Amount)));
        }

        public void Approve()
        {
            EnsureDraft();
            Status = DistributionStatus.Approved;
            Touch();
        }

        // The service removes the documents first; it refuses when one of them has a payment.
        public void Cancel()
        {
            if (Status != DistributionStatus.Approved)
                throw new InvalidOperationException("Only an approved distribution can be cancelled.");
            Status = DistributionStatus.Cancelled;
            Touch();
        }

        private void Set(DistributionKind kind, DateOnly? periodFrom, DateOnly? periodTo, DateOnly recordDate, int currencyId,
            decimal periodResult, decimal retainedBefore, decimal uncollectedRevenue, decimal proposedAmount, decimal amount, string? notes)
        {
            EnsureDraft();
            if (currencyId <= 0) throw new ArgumentException("Choose the currency.");
            if (DistributionRules.Round(amount) != amount) throw new ArgumentException("The amount can have 2 decimals at most.");

            notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            if (notes?.Length > NotesMaxLength)
                throw new ArgumentException($"Notes can't be longer than {NotesMaxLength} characters.");

            Kind = kind;
            PeriodFrom = periodFrom;
            PeriodTo = periodTo;
            RecordDate = recordDate;
            CurrencyId = currencyId;
            PeriodResult = periodResult;
            RetainedBefore = retainedBefore;
            UncollectedRevenue = uncollectedRevenue;
            ProposedAmount = proposedAmount;
            Amount = amount;
            Notes = notes;
            Touch();
        }

        private void EnsureDraft()
        {
            if (Status != DistributionStatus.Draft)
                throw new InvalidOperationException("Only a draft can be changed.");
        }
    }

    /// <summary>One shareholder's part. Its balance is the document made on approval.</summary>
    public class DistributionLine
    {
        public int Id { get; private set; }
        public int DistributionId { get; private set; }
        public int HolderId { get; private set; }
        public Company Holder { get; private set; } = null!;
        public decimal Percentage { get; private set; }   // on the record date
        public decimal Amount { get; private set; }
        public int? DocumentId { get; private set; }
        public Document? Document { get; private set; }

        private DistributionLine() { }

        internal static DistributionLine Create(int holderId, decimal percentage, decimal amount) =>
            new() { HolderId = holderId, Percentage = percentage, Amount = amount };

        public void Attach(Document document) => Document = document;

        public void Detach()
        {
            Document = null;
            DocumentId = null;
        }
    }
}
