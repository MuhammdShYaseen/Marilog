using Marilog.Domain.Common;
using Marilog.Domain.Entities.SystemEntities;
using Marilog.Kernel.Enums;

namespace Marilog.Ship.Domain.Entities
{
    /// <summary>
    /// One row: the vessel this installation belongs to and its basic settings.
    /// Editable until the initial setup is completed.
    /// The ship's base currency is the Currency marked IsBaseCurrency (same as Marilog).
    /// </summary>
    public class ShipSetup : Entity
    {
        public int VesselId { get; private set; }
        public Vessel Vessel { get; private set; } = null!;
        public WagesPaidBy DefaultWagesPaidBy { get; private set; }
        public bool IsCompleted { get; private set; }
        public DateTime? CompletedAt { get; private set; }

        /// <summary>Ship license from the office (LicenseCodec text), encrypted with ShipKeyProtector.</summary>
        public string? LicenseProtected { get; private set; }

        /// <summary>Latest time the program ran — a date going backwards means the clock was turned back.</summary>
        public DateTime? LastSeenUtc { get; private set; }

        private ShipSetup() { }

        public static ShipSetup Create(int vesselId, WagesPaidBy defaultWagesPaidBy)
        {
            ShipGuard.Id(vesselId, nameof(VesselId));
            if (!Enum.IsDefined(defaultWagesPaidBy)) throw new ArgumentException("Invalid WagesPaidBy.");

            return new ShipSetup
            {
                VesselId = vesselId,
                DefaultWagesPaidBy = defaultWagesPaidBy
            };
        }

        public void Update(WagesPaidBy defaultWagesPaidBy)
        {
            EnsureNotCompleted();
            if (!Enum.IsDefined(defaultWagesPaidBy)) throw new ArgumentException("Invalid WagesPaidBy.");

            DefaultWagesPaidBy = defaultWagesPaidBy;
            Touch();
        }

        /// <summary>
        /// Also after the setup is locked: a renewed license comes every year.
        /// ShipSetupService checks that a renewal is for the same vessel.
        /// </summary>
        public void SetLicense(string licenseProtected)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(licenseProtected);
            LicenseProtected = licenseProtected;
            Touch();
        }

        /// <summary>Moves forward only: turning the clock back never lowers it.</summary>
        public void Seen(DateTime nowUtc)
        {
            if (LastSeenUtc is null || nowUtc > LastSeenUtc) LastSeenUtc = nowUtc;
        }

        public void Complete()
        {
            EnsureNotCompleted();
            if (LicenseProtected is null)
                throw new InvalidOperationException("Paste the ship license from the office before completing the setup.");

            IsCompleted = true;
            CompletedAt = DateTime.UtcNow;
            Touch();
        }

        /// <summary>Opens the setup for one edit — only after a correct unlock code.</summary>
        public void Reopen()
        {
            if (!IsCompleted)
                throw new InvalidOperationException("The setup is not locked.");

            IsCompleted = false;
            CompletedAt = null;
            Touch();
        }

        private void EnsureNotCompleted()
        {
            if (IsCompleted)
                throw new InvalidOperationException("The initial setup is already completed and locked.");
        }
    }
}