using Marilog.Domain.Common;
using Marilog.Kernel.Enums;
using Marilog.Kernel.Rules;

namespace Marilog.Domain.Entities.SystemEntities
{
    /// <summary>
    /// Who manages a vessel for its registered owner, from one date to another, and for what fee.
    /// The fee is always computed from here (CompanyResultService); it is never posted as a document.
    /// </summary>
    public class ManagementAgreement : Entity
    {
        public const int NotesMaxLength = 500;

        public int VesselId { get; private set; }
        public Vessel Vessel { get; private set; } = null!;
        public int ManagerId { get; private set; }
        public Company Manager { get; private set; } = null!;
        public FeeBasis FeeBasis { get; private set; }
        public decimal Amount { get; private set; }        // money for the fixed bases, a percentage for the others
        public int? CurrencyId { get; private set; }       // fixed bases only
        public Currency? Currency { get; private set; }
        public DateOnly FromDate { get; private set; }
        public DateOnly? ToDate { get; private set; }      // null = still running
        public string? Notes { get; private set; }

        private ManagementAgreement() { }

        public static ManagementAgreement Create(int vesselId, int managerId, FeeBasis feeBasis, decimal amount,
            int? currencyId, DateOnly fromDate, DateOnly? toDate = null, string? notes = null)
        {
            if (vesselId <= 0) throw new ArgumentException("Invalid VesselId.");

            var agreement = new ManagementAgreement { VesselId = vesselId };
            agreement.Set(managerId, feeBasis, amount, currencyId, fromDate, toDate, notes);
            return agreement;
        }

        public void Update(int managerId, FeeBasis feeBasis, decimal amount, int? currencyId,
            DateOnly fromDate, DateOnly? toDate, string? notes)
        {
            Set(managerId, feeBasis, amount, currencyId, fromDate, toDate, notes);
            Touch();
        }

        private void Set(int managerId, FeeBasis feeBasis, decimal amount, int? currencyId,
            DateOnly fromDate, DateOnly? toDate, string? notes)
        {
            if (managerId <= 0) throw new ArgumentException("Choose the manager.");
            if (!Enum.IsDefined(feeBasis)) throw new ArgumentException("Invalid fee basis.");
            if (amount <= 0) throw new ArgumentException("The fee must be more than 0.");
            if (toDate < fromDate) throw new ArgumentException("The end date can't be before the start date.");

            var isPercentage = ManagementFeeRules.IsPercentage(feeBasis);
            if (isPercentage && amount > 100) throw new ArgumentException("A percentage fee can't be more than 100%.");
            if (!isPercentage && currencyId is null) throw new ArgumentException("A fixed fee needs a currency.");

            notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            if (notes?.Length > NotesMaxLength)
                throw new ArgumentException($"Notes can't be longer than {NotesMaxLength} characters.");

            ManagerId = managerId;
            FeeBasis = feeBasis;
            Amount = amount;
            CurrencyId = isPercentage ? null : currencyId;
            FromDate = fromDate;
            ToDate = toDate;
            Notes = notes;
        }
    }
}
