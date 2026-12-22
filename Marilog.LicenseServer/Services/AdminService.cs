using Marilog.Kernel.Licensing;
using Marilog.LicenseServer.Data;
using Marilog.LicenseServer.DTOs;
using Marilog.LicenseServer.Interfaces;
using Marilog.LicenseServer.Services.Https;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Marilog.LicenseServer.Services
{
    /// <summary>Everything the control panel reads and changes. Each change is written to the activity log.</summary>
    public class AdminService : IAdminService
    {
        private readonly IDbContextFactory<LicenseDbContext> _dbFactory;
        private readonly AuthenticationStateProvider _auth;
        private readonly CloudflareDns _dns;
        private readonly HttpsSettings _https;

        public AdminService(IDbContextFactory<LicenseDbContext> dbFactory, AuthenticationStateProvider auth,
            CloudflareDns dns, HttpsSettings https)
        {
            _dbFactory = dbFactory;
            _auth = auth;
            _dns = dns;
            _https = https;
        }

        // ── Reads ────────────────────────────────────────────────────────────────

        public async Task<DashboardView> GetDashboardAsync()
        {
            var companies = await GetCompaniesAsync();
            var active = companies.Where(x => x.IsActive).ToList();

            var needAttention = active
                .Where(x => !x.IsActivated || x.State != LicenseState.Valid)
                .OrderBy(x => x.ExpiresOn)
                .ToList();

            await using var db = await _dbFactory.CreateDbContextAsync();
            var ships = await db.ShipLicenses.CountAsync();

            return new DashboardView(
                active.Count(x => x.State == LicenseState.Valid),
                active.Count(x => x.State == LicenseState.ExpiringSoon),
                active.Count(x => x.State == LicenseState.Grace),
                active.Count(x => x.State == LicenseState.Expired),
                companies.Count(x => !x.IsActive),
                active.Count(x => !x.IsActivated),
                ships,
                needAttention,
                await GetActivityAsync(null, 15));
        }

        public async Task<List<CompanyRow>> GetCompaniesAsync()
        {
            var now = DateTime.UtcNow;
            await using var db = await _dbFactory.CreateDbContextAsync();
            var companies = await db.Companies.AsNoTracking()
                .Select(x => new { Company = x, ShipCount = x.Ships.Count })
                .ToListAsync();

            return companies
                .Select(x => new CompanyRow(x.Company.Id, x.Company.Name, x.Company.ExpiresOn, x.Company.GetState(now),
                    x.Company.IsActive, x.Company.IsActivated, x.ShipCount, x.Company.LastSeenAtUtc, x.Company.LastSeenVersion,
                    x.Company.IsTrial))
                .OrderBy(x => x.Name)
                .ToList();
        }

        public async Task<CompanyView?> GetCompanyAsync(int id)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            var c = await db.Companies.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return null;

            return new CompanyView(c.Id, c.Name, c.ExpiresOn, c.OfficeGraceDays, c.ShipGraceDays,
                c.GetState(DateTime.UtcNow), c.IsActive, c.Notes, c.ActivationCode, c.ActivationCodeExpiresAtUtc,
                   c.IsActivated, c.ActivatedAtUtc, c.LastSeenAtUtc, c.LastSeenVersion, c.CreatedAtUtc, c.IsTrial, c.Edition, c.HostName);
        }

        public async Task<List<ShipRow>> GetShipsAsync(int? companyId)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            return await db.ShipLicenses.AsNoTracking()
                .Where(x => companyId == null || x.CompanyId == companyId)
                .OrderBy(x => x.Company.Name).ThenBy(x => x.VesselName)
                .Select(x => new ShipRow(x.CompanyId, x.Company.Name, x.ImoNumber, x.VesselName,
                    x.FirstIssuedAtUtc, x.LastIssuedAtUtc, x.IssueCount))
                .ToListAsync();
        }

        public async Task<List<ActivityRow>> GetActivityAsync(int? companyId, int take)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            return await db.ActivityLogs.AsNoTracking()
                .Where(x => companyId == null || x.CompanyId == companyId)
                .OrderByDescending(x => x.Id)
                .Take(take)
                .Select(x => new ActivityRow(x.AtUtc, x.CompanyId,
                    db.Companies.Where(c => c.Id == x.CompanyId).Select(c => c.Name).FirstOrDefault(),
                    x.Action, x.Details, x.Actor, x.IpAddress))
                .ToListAsync();
        }

        public async Task<List<CustomerRow>> GetCustomersAsync()
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            return await db.Customers.AsNoTracking()
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new CustomerRow(x.Id, x.Email, x.ContactName, x.CompanyName, x.CompanyId,
                    x.EmailVerifiedAtUtc != null, x.CreatedAtUtc, x.LastLoginAtUtc))
                .ToListAsync();
        }

        // ── Changes ──────────────────────────────────────────────────────────────

        /// <summary>A change that belongs to no company (email settings, …) in the activity log.</summary>
        public async Task RecordAsync(ActivityAction action, string? details)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            var state = await _auth.GetAuthenticationStateAsync();
            db.ActivityLogs.Add(ActivityLog.Create(null, action, details, state.User.Identity?.Name ?? "?", null, DateTime.UtcNow));
            await db.SaveChangesAsync();
        }

        public async Task<int> CreateCompanyAsync(CompanyForm form)
        {
            var now = DateTime.UtcNow;
            await using var db = await _dbFactory.CreateDbContextAsync();
            var host = form.Edition == LicenseEdition.Server ? await CheckedHostAsync(db, form.ShortName, null) : null;

            var company = Company.Create(form.Name, form.Edition, ToDate(form.ExpiresOn), form.OfficeGraceDays,
                form.ShipGraceDays, form.Notes, now);
            db.Companies.Add(company);
            await db.SaveChangesAsync();

            // Server: its HTTPS name from the start (the typed short name, else the first word of the company name).
            if (form.Edition == LicenseEdition.Server && _https.Domain != "")
                company.ChangeHostName(host ?? await HostNames.NewAsync(db, company, _https.Domain));

            await LogAsync(db, company.Id, ActivityAction.CompanyCreated,
                $"Expires {company.ExpiresOn:yyyy-MM-dd}{(company.HostName is null ? "" : $", {company.HostName}")}");
            return company.Id;
        }

        public async Task UpdateCompanyAsync(int id, CompanyForm form)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            var company = await FindAsync(db, id);
            var newHost = form.Edition == LicenseEdition.Server ? await CheckedHostAsync(db, form.ShortName, id) : null;

            var before = $"{company.Name}, {company.Edition}, expires {company.ExpiresOn:yyyy-MM-dd}, grace {company.OfficeGraceDays}/{company.ShipGraceDays}";
            company.Update(form.Name, form.Edition, ToDate(form.ExpiresOn), form.OfficeGraceDays, form.ShipGraceDays, form.Notes);
            var after = $"{company.Name}, {company.Edition}, expires {company.ExpiresOn:yyyy-MM-dd}, grace {company.OfficeGraceDays}/{company.ShipGraceDays}";

            if (newHost is not null && newHost != company.HostName)
            {
                // The old name stops now; Marilog Server gets the new one and its certificate within about 20 minutes.
                if (company.HostName is not null && _https.IsConfigured)
                    await _dns.DeleteAddressAsync(company.HostName, CancellationToken.None);
                before += $", {company.HostName ?? "no address"}";
                after += $", {newHost}";
                company.ChangeHostName(newHost);
            }

            await LogAsync(db, id, ActivityAction.CompanyUpdated, $"{before} → {after}");
        }

        // The short name typed in the company dialog, checked; null when left empty.
        private async Task<string?> CheckedHostAsync(LicenseDbContext db, string? shortName, int? companyId)
        {
            var label = shortName?.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(label)) return null;
            if (_https.Domain == "") throw new InvalidOperationException("Set Https:Domain in appsettings.json first.");
            if (HostNames.Problem(label) is { } problem) throw new ArgumentException(problem);

            var host = $"{label}.{_https.Domain}";
            if (await db.Companies.AnyAsync(x => x.HostName == host && x.Id != companyId))
                throw new InvalidOperationException($"{host} is already used by another company.");
            return host;
        }

        public async Task<DateOnly> RenewAsync(int id)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            var company = await FindAsync(db, id);

            var old = company.ExpiresOn;
            var expiresOn = company.Renew(DateTime.UtcNow);

            await LogAsync(db, id, ActivityAction.Renewed, $"{old:yyyy-MM-dd} → {expiresOn:yyyy-MM-dd}");
            return expiresOn;
        }

        public async Task<string> NewActivationCodeAsync(int id)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            var company = await FindAsync(db, id);

            var wasActivated = company.IsActivated;
            var code = company.NewActivationCode(DateTime.UtcNow);

            await LogAsync(db, id, ActivityAction.ActivationCodeIssued,
                wasActivated ? "The previous office key was revoked." : null);
            return code;
        }

        public async Task SetActiveAsync(int id, bool isActive)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            var company = await FindAsync(db, id);
            if (company.IsActive == isActive) return;

            company.SetActive(isActive);
            await LogAsync(db, id, isActive ? ActivityAction.Reactivated : ActivityAction.Deactivated, null);
        }

        // ── Helpers ──────────────────────────────────────────────────────────────

        private static async Task<Company> FindAsync(LicenseDbContext db, int id) =>
            await db.Companies.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException($"Company {id} not found.");

        private static DateOnly ToDate(DateTime? value) =>
            value is null
                ? throw new ArgumentException("The expiry date is required.")
                : DateOnly.FromDateTime(value.Value);

        // Saves the pending change together with its log line.
        private async Task LogAsync(LicenseDbContext db, int companyId, ActivityAction action, string? details)
        {
            var state = await _auth.GetAuthenticationStateAsync();
            var actor = state.User.Identity?.Name ?? "?";
            db.ActivityLogs.Add(ActivityLog.Create(companyId, action, details, actor, null, DateTime.UtcNow));
            await db.SaveChangesAsync();
        }
    }
}