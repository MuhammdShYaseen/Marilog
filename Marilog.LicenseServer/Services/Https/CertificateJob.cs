using Marilog.LicenseServer.Data;
using Microsoft.EntityFrameworkCore;

namespace Marilog.LicenseServer.Services.Https
{
    /// <summary>
    /// Every 10 minutes: a certificate for each Marilog Server that has an HTTPS address and none yet,
    /// or one ending within 30 days (Let's Encrypt certificates last 90 days). Marilog Server picks it up itself.
    /// </summary>
    public sealed class CertificateJob(IServiceScopeFactory scopes, HttpsSettings settings, ILogger<CertificateJob> logger)
        : BackgroundService
    {
        // A failed name waits an hour: Let's Encrypt allows only a few failed checks per hour.
        private readonly Dictionary<string, DateTime> _failedAtUtc = [];

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!settings.IsConfigured)
            {
                logger.LogWarning("The Https settings are not complete: Marilog Server gets no HTTPS certificates.");
                return;
            }

            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(10));
            do
            {
                try
                {
                    await RunOnceAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning(ex, "Certificate run failed; next try in 10 minutes.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }

        private async Task RunOnceAsync(CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            var renewBefore = now.AddDays(30);

            await using var scope = scopes.CreateAsyncScope();
            var acme = scope.ServiceProvider.GetRequiredService<AcmeCertificates>();
            await using var db = await scope.ServiceProvider
                .GetRequiredService<IDbContextFactory<LicenseDbContext>>().CreateDbContextAsync(ct);

            var due = await db.Companies
                .Where(x => x.IsActive && x.HostName != null
                    && (x.CertificateExpiresAtUtc == null || x.CertificateExpiresAtUtc < renewBefore))
                .ToListAsync(ct);

            foreach (var company in due)
            {
                var host = company.HostName!;
                if (_failedAtUtc.TryGetValue(host, out var failedAt) && now - failedAt < TimeSpan.FromHours(1))
                    continue;
                try
                {
                    var (certificatePem, keyPem, expiresAtUtc) = await acme.IssueAsync(host, ct);
                    company.SetCertificate(certificatePem, keyPem, expiresAtUtc);
                    db.ActivityLogs.Add(ActivityLog.Create(company.Id, ActivityAction.CertificateIssued,
                        $"{host} until {expiresAtUtc:yyyy-MM-dd}", "system", null, now));
                    await db.SaveChangesAsync(ct);
                    _failedAtUtc.Remove(host);
                    logger.LogInformation("Certificate issued for {Host} until {Expires:yyyy-MM-dd}.", host, expiresAtUtc);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _failedAtUtc[host] = now;
                    logger.LogWarning(ex, "Certificate for {Host} failed; next try in one hour.", host);
                }
            }
        }
    }
}