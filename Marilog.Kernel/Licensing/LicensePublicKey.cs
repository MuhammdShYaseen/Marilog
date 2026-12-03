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
            REPLACE-WITH-THE-KEY-FROM-generate-keys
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