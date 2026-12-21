using Certes;
using Certes.Acme;
using Certes.Acme.Resource;
using System.Security.Cryptography.X509Certificates;

namespace Marilog.LicenseServer.Services.Https
{
    /// <summary>Let's Encrypt certificates, checked through a DNS TXT record: the office server needs no open port.</summary>
    public sealed class AcmeCertificates(CloudflareDns dns, HttpsSettings settings, ILogger<AcmeCertificates> logger)
    {
        public async Task<(string CertificatePem, string KeyPem, DateTime ExpiresAtUtc)> IssueAsync(string host,
            CancellationToken ct)
        {
            var acme = new AcmeContext(WellKnownServers.LetsEncryptV2, AccountKey());
            await acme.NewAccount(settings.AcmeEmail, true);   // the same account every time (same key)

            var order = await acme.NewOrder(new[] { host });
            var authz = (await order.Authorizations()).First();
            var challenge = await authz.Dns();

            var txtId = await dns.AddTxtAsync($"_acme-challenge.{host}", acme.AccountKey.DnsTxt(challenge.Token), ct);
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(20), ct);   // time for the record to reach Cloudflare's servers
                await challenge.Validate();
                await WaitUntilValidAsync(authz, challenge, host, ct);

                var key = KeyFactory.NewKey(KeyAlgorithm.ES256);
                var chain = await order.Generate(new CsrInfo { CommonName = host }, key);
                var certificatePem = chain.ToPem();
                using var certificate = X509Certificate2.CreateFromPem(certificatePem);
                return (certificatePem, key.ToPem(), certificate.NotAfter.ToUniversalTime());
            }
            finally
            {
                try { await dns.DeleteAsync(txtId, CancellationToken.None); }
                catch (Exception ex) { logger.LogWarning(ex, "The TXT record of {Host} was not removed.", host); }
            }
        }

        private static async Task WaitUntilValidAsync(IAuthorizationContext authz, IChallengeContext challenge, string host,
            CancellationToken ct)
        {
            for (var i = 0; i < 30; i++)
            {
                var status = (await authz.Resource()).Status;
                if (status == AuthorizationStatus.Valid) return;
                if (status == AuthorizationStatus.Invalid)
                    throw new InvalidOperationException(
                        $"Let's Encrypt refused {host}: {(await challenge.Resource()).Error?.Detail}");
                await Task.Delay(TimeSpan.FromSeconds(2), ct);
            }
            throw new TimeoutException($"Let's Encrypt did not answer for {host} within one minute.");
        }

        // One Let's Encrypt account for all customers; its key is kept next to the database.
        private IKey AccountKey()
        {
            if (File.Exists(settings.AccountKeyFile))
                return KeyFactory.FromPem(File.ReadAllText(settings.AccountKeyFile));

            var key = KeyFactory.NewKey(KeyAlgorithm.ES256);
            File.WriteAllText(settings.AccountKeyFile, key.ToPem());
            return key;
        }
    }
}