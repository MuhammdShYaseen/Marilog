using Marilog.Kernel.Licensing;

namespace Marilog.Application.Services.ApplicationServices.Licensing
{
    public sealed record LicenseCheck(bool CanWrite, LicenseState? State, string? Message);

    /// <summary>
    /// The license as it is now, kept in memory so every request is checked without the database.
    /// Loaded at startup and after every activation or refresh (LicenseService).
    /// </summary>
    public sealed class LicenseGate
    {
        private readonly object _lock = new();
        private CompanyLicense? _license;
        private DateTime _lastSeenUtc;

        public CompanyLicense? License
        {
            get { lock (_lock) return _license; }
        }

        /// <summary>A text that is missing or not genuinely signed counts as "not activated".</summary>
        public void Load(string? licenseText, DateTime lastSeenUtc)
        {
            var license = LicenseCodec.ReadCompany(licenseText);
            lock (_lock)
            {
                _license = license;
                _lastSeenUtc = lastSeenUtc;
            }
        }

        public LicenseCheck Check(DateTime nowUtc)
        {
            if (LicenseSwitch.RunWithoutLicense) return new LicenseCheck(true, null, null);

            CompanyLicense? license;
            DateTime lastSeenUtc;
            lock (_lock)
            {
                license = _license;
                lastSeenUtc = _lastSeenUtc;
            }

            if (license is null)
                return new LicenseCheck(false, null,
                    "Marilog is not activated. Data can be read and backed up, but not changed. " +
                    "A super admin can activate it from the License page.");

            if (LicenseRules.IsClockRolledBack(lastSeenUtc, nowUtc))
                return new LicenseCheck(false, LicenseState.Expired,
                    "The date on the server computer is earlier than the last time Marilog ran. " +
                    "Correct the date to continue; until then data can only be read.");

            var expires = license.ExpiresAtUtc.ToString("yyyy-MM-dd");
            var state = LicenseRules.GetState(license.ExpiresAtUtc, license.GraceDays, nowUtc);

            return state switch
            {
                LicenseState.Valid => new LicenseCheck(true, state, null),

                LicenseState.ExpiringSoon => new LicenseCheck(true, state,
                    $"The Marilog subscription ends on {expires}. Contact your provider to renew it."),

                LicenseState.Grace => new LicenseCheck(true, state,
                    $"The Marilog subscription ended on {expires}. Marilog becomes read only on " +
                    $"{license.ExpiresAtUtc.AddDays(license.GraceDays):yyyy-MM-dd}. Contact your provider to renew it."),

                _ => new LicenseCheck(false, state,
                    $"The Marilog subscription ended on {expires}. Data can be read and backed up, but not changed. " +
                    "Contact your provider to renew it.")
            };
        }
    }
}