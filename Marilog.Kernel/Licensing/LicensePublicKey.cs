using System.Security.Cryptography;

namespace Marilog.Kernel.Licensing
{
    /// <summary>
    /// Public half of the license signing key. Safe to publish.
    /// Replace the PEM below with the one printed by:  dotnet Marilog.LicenseServer.dll generate-keys &lt;folder&gt;
    /// The private half never enters the repository.
    /// </summary>
    public static class LicensePublicKey
    {
        public const string Pem = """
            -----BEGIN PUBLIC KEY-----
            MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAE5ecTxctxQQ4yyt5XL6Z4TdZu9k3m
            /jmLbBW+Vg3I2hr46pbP9YMZJ8mlVpCDBC7V3z/vq77Bu2a3gWCy6sAhBQ==
            -----END PUBLIC KEY-----
            """;

        public static ECDsa Create()
        {
            var key = ECDsa.Create();
            key.ImportFromPem(Pem);
            return key;
        }
    }
}