using Marilog.Contracts.DTOs.Responses;

namespace Marilog.Web.Client.Common
{
    /// <summary>
    /// Lists taken from the database and added to the AI prompt, so the AI writes
    /// names and codes exactly as Marilog stores them instead of guessing.
    /// </summary>
    public static class JsonImportHints
    {
        public static string Join(params string?[] sections) =>
            string.Join("\n\n", sections.Where(s => !string.IsNullOrWhiteSpace(s)));

        public static string? Countries(IEnumerable<CountryResponse> countries, string field) =>
            List($"For \"{field}\" use one of these country codes (code = name):",
                countries.OrderBy(c => c.Code).Select(c => $"{c.Code} = {c.Name}"));

        public static string? Currencies(IEnumerable<CurrencyResponse> currencies, string field = "currency") =>
            List($"For \"{field}\" use one of these currency codes:",
                currencies.OrderBy(c => c.Code).Select(c => c.Code));

        public static string? DocumentTypes(IEnumerable<DocumentTypeResponse> types, string field = "docType") =>
            List($"For \"{field}\" use the code of the matching type from this list (code = name):",
                types.OrderBy(t => t.Code).Select(t => $"{t.Code} = {t.Name}"));

        public static string? Companies(IEnumerable<CompanyResponse> companies, params string[] fields) =>
            List($"For {Fields(fields)} copy the company name exactly from this list only when it is clearly the same company; " +
                 "otherwise write the name exactly as printed on the document:",
                companies.Select(c => c.Name).OrderBy(n => n));

        public static string? Vessels(IEnumerable<VesselLookupResponse> vessels, string field = "vessel") =>
            List($"For \"{field}\" copy only the vessel name (without the IMO) from this list when it is clearly the same vessel; " +
                 "otherwise write the name or IMO number exactly as printed:",
                vessels.OrderBy(v => v.Name)
                       .Select(v => string.IsNullOrWhiteSpace(v.IMONumber) ? v.Name : $"{v.Name} (IMO {v.IMONumber})"));

        public static string? Banks(IEnumerable<BankResponse> banks, params string[] fields) =>
            List($"For {Fields(fields)} write the SWIFT/BIC from this list when it is clearly the same bank " +
                 "(the bank name when it has no BIC); otherwise write the BIC or name exactly as printed (BIC = name):",
                banks.OrderBy(b => b.BankName)
                     .Select(b => string.IsNullOrWhiteSpace(b.SwiftBic) ? b.BankName : $"{b.SwiftBic} = {b.BankName}"));

        /// <summary>A plain list of names for one field, e.g. parent banks.</summary>
        public static string? Names(IEnumerable<string?> names, string field, string what) =>
            List($"For \"{field}\" copy the {what} name exactly from this list only when it is clearly the same; " +
                 "otherwise write it exactly as printed:",
                names.OrderBy(n => n));

        /// <summary>The allowed names of an enum, e.g. certificate types.</summary>
        public static string? EnumValues<TEnum>(string field) where TEnum : struct, Enum =>
            List($"For \"{field}\" use exactly one of these values (Other when none fits):",
                Enum.GetNames<TEnum>());
        private static string? List(string header, IEnumerable<string?> lines)
        {
            var items = lines.Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => l!.Trim()).Distinct().ToList();
            return items.Count == 0 ? null : header + "\n" + string.Join("\n", items);
        }

        private static string Fields(string[] fields) =>
            string.Join(" and ", fields.Select(f => $"\"{f}\""));
    }
}