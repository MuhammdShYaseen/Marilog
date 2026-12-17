namespace Marilog.Kernel.Licensing
{
    public static class LicenseRules
    {
        public const int WarningDays = 30;
        public const int DefaultOfficeGraceDays = 15;
        public const int DefaultShipGraceDays = 60;
        public const int MaxGraceDays = 365;

        // The office renews its license every hour (and gets a new key each time). A license not renewed for this many days
        // (no internet, the server blocked, or the subscription stopped) makes Marilog read only.
        public const int OfficeOfflineDays = 15;
        public const int OfflineWarningDays = 3;
        public static LicenseState GetState(DateTime expiresAtUtc, int graceDays, DateTime nowUtc)
        {
            if (nowUtc <= expiresAtUtc)
                return nowUtc >= expiresAtUtc.AddDays(-WarningDays) ? LicenseState.ExpiringSoon : LicenseState.Valid;

            return nowUtc <= expiresAtUtc.AddDays(graceDays) ? LicenseState.Grace : LicenseState.Expired;
        }

        /// <summary>
        /// The clock was moved back more than a day since the program last ran.
        /// Treated like an expired license until the clock is correct again.
        /// </summary>
        public static bool IsClockRolledBack(DateTime? lastSeenUtc, DateTime nowUtc) =>
            lastSeenUtc is not null && nowUtc < lastSeenUtc.Value.AddDays(-1);

        /// <summary>"IMO 9123456" → "9123456"</summary>
        public static string NormalizeImo(string? imoNumber)
        {
            var imo = (imoNumber ?? string.Empty).Replace(" ", string.Empty).Trim().ToUpperInvariant();
            return imo.StartsWith("IMO") ? imo[3..] : imo;
        }

        /// <summary>7 digits with a correct check digit (the last digit).</summary>
        public static bool IsValidImo(string? imoNumber)
        {
            var imo = NormalizeImo(imoNumber);
            if (imo.Length != 7 || !imo.All(char.IsAsciiDigit)) return false;

            var sum = 0;
            for (var i = 0; i < 6; i++)
                sum += (imo[i] - '0') * (7 - i);

            return sum % 10 == imo[6] - '0';
        }
    }
}