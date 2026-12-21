using Marilog.Kernel.Licensing;
using Marilog.Kernel.Rules;
using Marilog.LicenseServer.Data;
using Marilog.LicenseServer.Services.Https;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace Marilog.LicenseServer.Services
{
    /// <summary>A refusal with the HTTP status and the message the office shows to its user.</summary>
    public sealed class LicenseApiException(int statusCode, string message) : Exception(message)
    {
        public int StatusCode { get; } = statusCode;
    }

    /// <summary>What Marilog (office) calls. Every call except activation carries the company key.</summary>
    public sealed class ClientApiService(IDbContextFactory<LicenseDbContext> dbFactory, LicenseSigner signer,
    CloudflareDns dns, HttpsSettings https)
    {
        private const string Actor = "office";

        public async Task<ActivateResponse> ActivateAsync(ActivateRequest request, string? appVersion, string? ip,
            CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            var code = Secrets.FormatActivationCode(request.ActivationCode);

            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var company = code is null ? null : await db.Companies.FirstOrDefaultAsync(x => x.ActivationCode == code, ct);
            if (company is null || !company.CanActivate(now))
                throw new LicenseApiException(StatusCodes.Status400BadRequest,
                    "The activation code is not valid or has expired. Ask your provider for a new one.");

            var companyKey = Secrets.NewCompanyKey();
            company.Activate(Secrets.Hash(companyKey), appVersion, now);
            db.ActivityLogs.Add(ActivityLog.Create(company.Id, ActivityAction.Activated,
                $"Version {appVersion ?? "?"}", Actor, ip, now));
            await db.SaveChangesAsync(ct);

            return new ActivateResponse(companyKey, signer.Sign(company.ToLicense(now)));
        }

        /// <summary>
        /// Called every hour by the office: the latest license and a new key. The old key stops working,
        /// so only the installation that renewed last keeps working — a copy with the old key is refused.
        /// </summary>
        public async Task<ActivateResponse> GetLicenseAsync(string? companyKey, string? appVersion, CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var company = await FindCompanyAsync(db, companyKey, ct);

            var newKey = Secrets.NewCompanyKey();
            company.ReplaceKey(Secrets.Hash(newKey), appVersion, now);
            await db.SaveChangesAsync(ct);

            return new ActivateResponse(newKey, signer.Sign(company.ToLicense(now)));
        }

        public async Task<IReadOnlyList<ShipLicenseItem>> GetShipsAsync(string? companyKey, CancellationToken ct)
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var company = await FindCompanyAsync(db, companyKey, ct);

            return await db.ShipLicenses.AsNoTracking()
                .Where(x => x.CompanyId == company.Id)
                .OrderBy(x => x.VesselName)
                .Select(x => new ShipLicenseItem(x.ImoNumber, x.VesselName, x.FirstIssuedAtUtc, x.LastIssuedAtUtc, x.IssueCount))
                .ToListAsync(ct);
        }

        /// <summary>New license for a vessel, or the same vessel again with the current expiry date (renewal).</summary>
        public async Task<LicenseResponse> IssueShipAsync(string? companyKey, IssueShipLicenseRequest request, string? ip,
            CancellationToken ct)
        {
            if (!LicenseRules.IsValidImo(request.ImoNumber))
                throw new LicenseApiException(StatusCodes.Status400BadRequest, "The IMO number is not valid.");

            if (!ShipUnlockRules.IsValidKey(request.ShipKey))
                throw new LicenseApiException(StatusCodes.Status400BadRequest, "The ship key is not valid.");

            var vesselName = request.VesselName?.Trim();
            if (string.IsNullOrWhiteSpace(vesselName) || vesselName.Length > 200)
                throw new LicenseApiException(StatusCodes.Status400BadRequest, "The vessel name is required (200 characters at most).");

            var ownerName = request.OwnerCompanyName?.Trim();
            if (string.IsNullOrWhiteSpace(ownerName) || ownerName.Length > 200)
                throw new LicenseApiException(StatusCodes.Status400BadRequest, "The owner company is required (200 characters at most).");

            var now = DateTime.UtcNow;
            await using var db = await dbFactory.CreateDbContextAsync(ct);

            var company = await FindCompanyAsync(db, companyKey, ct);
            if (company.GetState(now) == LicenseState.Expired)
                throw new LicenseApiException(StatusCodes.Status403Forbidden,
                    "The subscription has expired. Renew it before issuing ship licenses.");

            var imo = LicenseRules.NormalizeImo(request.ImoNumber);
            var record = await db.ShipLicenses.FirstOrDefaultAsync(x => x.CompanyId == company.Id && x.ImoNumber == imo, ct);
            if (record is null)
                db.ShipLicenses.Add(IssuedShipLicense.Create(company.Id, imo, vesselName, now));
            else
                record.Reissue(vesselName, now);

            db.ActivityLogs.Add(ActivityLog.Create(company.Id, ActivityAction.ShipLicenseIssued,
                $"IMO {imo} — {vesselName}", Actor, ip, now));
            await db.SaveChangesAsync(ct);

            var shipKey = request.ShipKey.Trim().ToUpperInvariant();
            return new LicenseResponse(signer.Sign(company.ToShipLicense(imo, vesselName, ownerName, shipKey, now)));
        }


        /// <summary>
        /// Marilog Server, every few hours: its HTTPS name points at the address it sends, and the certificate
        /// comes back once CertificateJob has it (minutes after the first call; renewed 30 days before expiry).
        /// </summary>
        public async Task<CertificateResponse> GetCertificateAsync(string? companyKey, CertificateRequest request,
            CancellationToken ct)
        {
            if (!https.IsConfigured)
                throw new LicenseApiException(StatusCodes.Status503ServiceUnavailable, "HTTPS addresses are not available yet.");

            var localIp = request.LocalIp?.Trim();
            if (!HttpsRules.IsPrivateIPv4(localIp))
                throw new LicenseApiException(StatusCodes.Status400BadRequest,
                    "The server address must be an address on the office network (such as 192.168.1.10).");

            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var company = await FindCompanyAsync(db, companyKey, ct);
            if (company.Edition != LicenseEdition.Server)
                throw new LicenseApiException(StatusCodes.Status403Forbidden, "Only Marilog Server has an HTTPS address.");

            var hostName = company.HostName ?? await NewHostNameAsync(db, company, ct);
            if (hostName != company.HostName || localIp != company.LocalIp)
            {
                await dns.SetAddressAsync(hostName, localIp!, ct);   // DNS first: nothing is saved if Cloudflare refuses
                company.SetHttpsAddress(hostName, localIp!);
                await db.SaveChangesAsync(ct);
            }

            return new CertificateResponse(hostName, company.CertificatePem, company.CertificateKeyPem);
        }

        private static readonly HashSet<string> ReservedNames = ["www", "api", "admin", "portal", "license", "updates", "mail"];

        // wka-ocean.marilog.app from the company name; the company id is added when the name is taken,
        // reserved, or has no Latin letters.
        private async Task<string> NewHostNameAsync(LicenseDbContext db, Company company, CancellationToken ct)
        {
            var label = new StringBuilder();
            foreach (var ch in company.Name.ToLowerInvariant())
            {
                if (ch is >= 'a' and <= 'z' or >= '0' and <= '9') label.Append(ch);
                else if (label.Length > 0 && label[^1] != '-') label.Append('-');
            }
            var name = label.ToString().Trim('-');
            if (name.Length > 40) name = name[..40].TrimEnd('-');
            if (name.Length == 0) name = $"c{company.Id}";

            var host = $"{name}.{https.Domain}";
            if (ReservedNames.Contains(name) || await db.Companies.AnyAsync(x => x.HostName == host && x.Id != company.Id, ct))
                host = $"{name}-{company.Id}.{https.Domain}";
            return host;
        }
        private static async Task<Company> FindCompanyAsync(LicenseDbContext db, string? companyKey, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(companyKey))
                throw new LicenseApiException(StatusCodes.Status401Unauthorized, "This installation is not activated.");

            var hash = Secrets.Hash(companyKey);
            var company = await db.Companies.FirstOrDefaultAsync(x => x.CompanyKeyHash == hash, ct)
                               ?? throw new LicenseApiException(StatusCodes.Status401Unauthorized,
                    "This license is now used by another Marilog installation, or a new activation code was issued. " +
                    "Activate again with a new code from the customer portal or your provider.");

            if (!company.IsActive)
                throw new LicenseApiException(StatusCodes.Status403Forbidden,
                    "This subscription is not active. Contact your provider.");

            return company;
        }
    }
}