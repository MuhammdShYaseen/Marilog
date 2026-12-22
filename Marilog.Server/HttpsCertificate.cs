using Marilog.Kernel;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace Marilog.Server
{
    /// <summary>
    /// This server's HTTPS certificate (wka-ocean.marilog.app), from the license server.
    /// Saved in C:\Marilog\Keys: HTTPS works at once after a restart. A renewal is used without a restart.
    /// </summary>
    public sealed class HttpsCertificate
    {
        private static string CertificateFile => Path.Combine(MarilogPaths.Keys, "https-certificate.pem");
        private static string KeyFile => Path.Combine(MarilogPaths.Keys, "https-key.pem");
        private static string HostFile => Path.Combine(MarilogPaths.Keys, "https-host.txt");

        private sealed record Current(string Host, string CertificatePem, SslStreamCertificateContext Context);
        private volatile Current? _current;

        public HttpsCertificate()
        {
            try
            {
                if (File.Exists(CertificateFile) && File.Exists(KeyFile) && File.Exists(HostFile))
                    _current = Load(File.ReadAllText(HostFile).Trim(), File.ReadAllText(CertificateFile), File.ReadAllText(KeyFile));
            }
            catch
            {
                // Damaged files: HttpsCertificateJob gets the certificate again.
            }
        }

        /// <summary>The HTTPS name once a certificate is in use; until then Marilog runs on HTTP only.</summary>
        public string? Host => _current?.Host;
        public SslStreamCertificateContext? Context => _current?.Context;

        /// <summary>The license server gave this server another name: HTTP only until its certificate comes.</summary>
        public void Forget()
        {
            _current = null;
            foreach (var file in new[] { CertificateFile, KeyFile, HostFile })
                if (File.Exists(file)) File.Delete(file);
        }
        /// <summary>Uses and saves a certificate from the license server. False when it is the one already in use.</summary>
        public bool Save(string host, string certificatePem, string keyPem)
        {
            if (_current is { } current && current.Host == host && current.CertificatePem == certificatePem)
                return false;

            _current = Load(host, certificatePem, keyPem);   // a bad certificate throws here: nothing is saved
            File.WriteAllText(CertificateFile, certificatePem);
            File.WriteAllText(KeyFile, keyPem);
            File.WriteAllText(HostFile, host);
            return true;
        }

        private static Current Load(string host, string certificatePem, string keyPem)
        {
            using var pemCertificate = X509Certificate2.CreateFromPem(certificatePem, keyPem);
            // Windows TLS cannot use the key of a certificate made from PEM; a PFX copy of it can.
            var certificate = X509CertificateLoader.LoadPkcs12(pemCertificate.Export(X509ContentType.Pkcs12), null);

            // The PEM holds the certificate, then Let's Encrypt's intermediate: browsers need both.
            var chain = new X509Certificate2Collection();
            chain.ImportFromPem(certificatePem);
            var intermediates = new X509Certificate2Collection();
            for (var i = 1; i < chain.Count; i++) intermediates.Add(chain[i]);

            return new Current(host, certificatePem, SslStreamCertificateContext.Create(certificate, intermediates, offline: true));
        }
    }
}