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
            PrintStamp.Update(license);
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
                    "Marilog is not activated on this computer, or its license was activated on another computer. " +
                    "Data can be read and backed up, but not changed. A super admin can activate it from the License page " +
                    "with a new activation code from the customer portal or your provider.");


            // A license for another edition (e.g. a Personal license on the server): read only.
            if (!ProgramEdition.Accepts(license.Edition))
                return new LicenseCheck(false, LicenseState.Expired,
                    $"This license is for Marilog {license.Edition}, and this program is Marilog {ProgramEdition.Current}. " +
                    "Data can be read and backed up, but not changed. Contact your provider for the right license.");

            if (LicenseRules.IsClockRolledBack(lastSeenUtc, nowUtc))
                return new LicenseCheck(false, LicenseState.Expired,
                    "The date on the server computer is earlier than the last time Marilog ran. " +
                    "Correct the date to continue; until then data can only be read.");

            // IssuedAtUtc = the last time the license server answered (the license is re-signed on every refresh).
            var lastContact = license.IssuedAtUtc.ToString("yyyy-MM-dd");
            var offlineUntil = license.IssuedAtUtc.AddDays(LicenseRules.OfficeOfflineDays);
            if (nowUtc > offlineUntil)
                return new LicenseCheck(false, LicenseState.Expired,
                    $"Marilog has not reached the license server since {lastContact}. Data can be read and backed up, but not changed. " +
                     "Connect the server computer to the internet and press Check now on the License page, or contact your provider.");

            var expires = license.ExpiresAtUtc.ToString("yyyy-MM-dd");
            var state = LicenseRules.GetState(license.ExpiresAtUtc, license.GraceDays, nowUtc);

            var check = state switch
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

            // Still working, but the server hasn't answered for a few days: warn before it turns read only.
            if (check.CanWrite && nowUtc > license.IssuedAtUtc.AddDays(LicenseRules.OfflineWarningDays))
            {
                var offline = $"Marilog has not reached the license server since {lastContact}. " +
                              $"It becomes read only on {offlineUntil:yyyy-MM-dd} unless the server computer connects to the internet.";
                return check with { Message = check.Message is null ? offline : $"{check.Message} {offline}" };
            }

            return check;
        }
    }
}