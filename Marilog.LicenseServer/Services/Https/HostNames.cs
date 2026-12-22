using Marilog.LicenseServer.Data;
using Microsoft.EntityFrameworkCore;

namespace Marilog.LicenseServer.Services.Https
{
    /// <summary>The short name of a Marilog Server address: wka in wka.marilog.app. Set by the admin on the company page.</summary>
    public static class HostNames
    {
        private static readonly HashSet<string> Reserved = ["www", "api", "admin", "portal", "license", "updates", "mail"];

        /// <summary>The first word of the company name in small Latin letters and digits ("WKA Ocean Shipping" → wka).</summary>
        public static string? Suggest(string companyName)
        {
            foreach (var word in companyName.ToLowerInvariant().Split(' ', '-', '.', ',', '_', '&', '/'))
            {
                var label = new string(word.Where(ch => ch is >= 'a' and <= 'z' or >= '0' and <= '9').ToArray());
                if (label.Length >= 2) return label.Length > 30 ? label[..30] : label;
            }
            return null;
        }

        /// <summary>Null when the short name can be used; else the reason.</summary>
        public static string? Problem(string label)
        {
            if (label.Length is < 2 or > 30) return "The short name must have 2 to 30 characters.";
            if (!label.All(ch => ch is >= 'a' and <= 'z' or >= '0' and <= '9' or '-') || label[0] == '-' || label[^1] == '-')
                return "The short name may have small English letters, digits and '-' (not first or last).";
            if (Reserved.Contains(label)) return $"'{label}' is reserved.";
            return null;
        }

        /// <summary>
        /// A name for a company that has none: the first word of its name; its id is added when that is taken
        /// or reserved, and used alone when the name has no Latin letters.
        /// </summary>
        public static async Task<string> NewAsync(LicenseDbContext db, Company company, string domain, CancellationToken ct = default)
        {
            var name = Suggest(company.Name) ?? $"c{company.Id}";
            var host = $"{name}.{domain}";
            if (Problem(name) is not null || await db.Companies.AnyAsync(x => x.HostName == host && x.Id != company.Id, ct))
                host = $"{name}-{company.Id}.{domain}";
            return host;
        }
    }
}