using Marilog.Application.Interfaces.Licensing;
using Marilog.Domain.Interfaces.Repositories;
using Marilog.Kernel.Licensing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Marilog.Server
{
    /// <summary>
    /// Sends this server's office-network address to the license server and takes back its HTTPS name
    /// and certificate. Every 10 minutes until the first certificate arrives, then every hour.
    /// </summary>
    public sealed class HttpsCertificateJob(HttpsCertificate certificate, IServiceScopeFactory scopes,
        IConfiguration config, ILogger<HttpsCertificateJob> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (LicenseSwitch.RunWithoutLicense) return;

            // The license job runs first at startup: it changes the company key.
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            while (true)
            {
                try
                {
                    await RunOnceAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning(ex, "HTTPS certificate check failed; trying again later.");
                }

                await Task.Delay(certificate.Context is null ? TimeSpan.FromMinutes(10) : TimeSpan.FromHours(1), stoppingToken);
            }
        }

        private async Task RunOnceAsync(CancellationToken ct)
        {
            var localIp = LocalIp();
            if (localIp is null)
            {
                logger.LogWarning("No office network address found for HTTPS. Set Server:LocalIp in server.settings.json.");
                return;
            }

            await using var scope = scopes.CreateAsyncScope();
            var companyKey = (await scope.ServiceProvider.GetRequiredService<IProductLicenseRepository>().GetAsync(ct)).CompanyKey;
            if (companyKey is null) return;   // not activated yet

            var answer = await scope.ServiceProvider.GetRequiredService<ILicenseServerClient>()
                .GetCertificateAsync(companyKey, new CertificateRequest(localIp), ct);
            // The admin gave this company another short name: the certificate in use is for the old name.
            if (certificate.Host is not null && certificate.Host != answer.Host)
            {
                certificate.Forget();
                logger.LogInformation("HTTPS name changed to {Host}; HTTP only until its certificate comes.", answer.Host);
            }
            if (answer.CertificatePem is null || answer.PrivateKeyPem is null)
            {
                logger.LogInformation("HTTPS address {Host} → {Ip}; the certificate is on its way.", answer.Host, localIp);
                return;
            }
            if (certificate.Save(answer.Host, answer.CertificatePem, answer.PrivateKeyPem))
                logger.LogInformation("HTTPS certificate in use: https://{Host}", answer.Host);
        }

        // Server:LocalIp, else the private IPv4 address of the network card with a gateway (the office network).
        // Server:LocalIp, else the private IPv4 address of a network card with a gateway (the office network).
        // Real cards first: a VPN or virtual card (10.2.0.2 from a VPN, Hyper-V, VMware...) only when nothing else.
        private string? LocalIp()
        {
            var set = config["Server:LocalIp"];
            if (!string.IsNullOrWhiteSpace(set)) return set.Trim();

            string[] virtualWords = ["vpn", "virtual", "vmware", "virtualbox", "wireguard", "tap-", "tunnel", "proton", "hyper-v"];

            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .Where(n => n.GetIPProperties().GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork))
                .OrderBy(n =>
                {
                    var isRealType = n.NetworkInterfaceType is NetworkInterfaceType.Ethernet
                        or NetworkInterfaceType.Wireless80211 or NetworkInterfaceType.GigabitEthernet;
                    var text = $"{n.Name} {n.Description}".ToLowerInvariant();
                    var looksVirtual = virtualWords.Any(text.Contains);
                    return isRealType && !looksVirtual ? 0 : isRealType ? 1 : 2;
                })
                .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                .Select(a => a.Address.ToString())
                .FirstOrDefault(HttpsRules.IsPrivateIPv4);
        }
    }
}