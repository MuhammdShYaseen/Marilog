using System.Text.RegularExpressions;

namespace Marilog.LicenseServer.Components.Shared
{
    public static partial class UiFormat
    {
        public static string Utc(DateTime? value) => value?.ToString("yyyy-MM-dd HH:mm") ?? "—";

        public static string Date(DateOnly value) => value.ToString("yyyy-MM-dd");

        /// <summary>"ShipLicenseIssued" → "Ship license issued"</summary>
        public static string Words<T>(T value) where T : Enum
        {
            var text = SplitWords().Replace(value.ToString(), " $1").ToLowerInvariant();
            return char.ToUpperInvariant(text[0]) + text[1..];
        }

        [GeneratedRegex("(?<!^)([A-Z])")]
        private static partial Regex SplitWords();
    }
}