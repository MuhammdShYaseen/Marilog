using Marilog.Kernel.Licensing;
using Marilog.Ship.Services.Unlock;

namespace Marilog.Ship.Services.License
{
    public sealed record ShipLicenseCheck(bool CanWrite, string? Message);

    /// <summary>
    /// The ship license as it is now, kept in memory so every save is checked without the database.
    /// Loaded at startup (ShipDatabase) and after a license is pasted (ShipSetupService).
    /// </summary>
    public sealed class ShipLicenseGate
    {
        private readonly object _lock = new();
        private ShipLicense? _license;
        private bool _required;
        private DateTime? _lastSeenUtc;

        public ShipLicense? License
        {
            get { lock (_lock) return _license; }
        }

        /// <param name="license">The saved license, or null when there is none or it cannot be read.</param>
        /// <param name="required">True once a license was saved or the setup was completed:
        /// from then on a missing or damaged license means read only.</param>
        public void Load(ShipLicense? license, bool required, DateTime? lastSeenUtc)
        {
            lock (_lock)
            {
                _license = license;
                _required = required;
                _lastSeenUtc = lastSeenUtc;
            }
        }

        public ShipLicenseCheck Check(DateTime nowUtc)
        {
            if (LicenseSwitch.RunWithoutLicense) return new ShipLicenseCheck(true, null);

            ShipLicense? license;
            bool required;
            DateTime? lastSeenUtc;
            lock (_lock)
            {
                license = _license;
                required = _required;
                lastSeenUtc = _lastSeenUtc;
            }

            // Initial setup still open: the program cannot be used before it is completed with a license.
            if (license is null)
                return required
                    ? new ShipLicenseCheck(false,
                        "The ship license on this computer is not valid. Ask the office for the ship license " +
                        "and paste it on the Setup page. Until then data can only be read.")
                    : new ShipLicenseCheck(true, null);

            if (LicenseRules.IsClockRolledBack(lastSeenUtc, nowUtc))
                return new ShipLicenseCheck(false,
                    "The date on this computer is earlier than the last time the program ran. " +
                    "Correct the date to continue; until then data can only be read.");

            var expires = license.ExpiresAtUtc.ToString("yyyy-MM-dd");
            return LicenseRules.GetState(license.ExpiresAtUtc, license.GraceDays, nowUtc) switch
            {
                LicenseState.Valid => new ShipLicenseCheck(true, null),

                LicenseState.ExpiringSoon => new ShipLicenseCheck(true,
                    $"The ship license ends on {expires}. Ask the office for the new license and paste it on the Setup page."),

                LicenseState.Grace => new ShipLicenseCheck(true,
                    $"The ship license ended on {expires}. The program becomes read only on " +
                    $"{license.ExpiresAtUtc.AddDays(license.GraceDays):yyyy-MM-dd}. " +
                    "Ask the office for the new license and paste it on the Setup page."),

                _ => new ShipLicenseCheck(false,
                    $"The ship license ended on {expires}. Data can be read and backed up, but not changed. " +
                    "Ask the office for the new license and paste it on the Setup page.")
            };
        }

        /// <summary>The license saved in ShipSetup, or null when there is none or it cannot be read.</summary>
        public static ShipLicense? ReadSaved(string? licenseProtected)
        {
            if (string.IsNullOrWhiteSpace(licenseProtected)) return null;
            try
            {
                return LicenseCodec.ReadShip(ShipKeyProtector.Unprotect(licenseProtected));
            }
            catch (Exception ex) when (ex is FormatException or System.Security.Cryptography.CryptographicException)
            {
                return null;
            }
        }
    }
}