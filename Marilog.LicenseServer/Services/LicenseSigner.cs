using System.Security.Cryptography;
using Marilog.Kernel.Licensing;

namespace Marilog.LicenseServer.Services
{
    /// <summary>
    /// Holds the private signing key for the life of the server.
    /// The key file lives outside the project and the repository (Licensing:PrivateKeyPath).
    /// </summary>
    public sealed class LicenseSigner : IDisposable
    {
        private readonly ECDsa _key;

        public LicenseSigner(IConfiguration configuration)
        {
            var path = configuration["Licensing:PrivateKeyPath"];
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                throw new InvalidOperationException(
                    $"Licensing:PrivateKeyPath is not set or the file was not found ('{path}'). " +
                    "Create the key once with:  dotnet Marilog.LicenseServer.dll generate-keys <folder>");

            _key = ECDsa.Create();
            _key.ImportFromPem(File.ReadAllText(path));

            EnsureMatchesPublicKey();
        }

        public string Sign(CompanyLicense license) => LicenseCodec.Sign(license, _key);
        public string Sign(ShipLicense license) => LicenseCodec.Sign(license, _key);

        // Fail at startup, not at the first customer: the programs only trust LicensePublicKey.Pem.
        private void EnsureMatchesPublicKey()
        {
            var test = new CompanyLicense(0, "startup-check", DateTime.UtcNow, DateTime.UtcNow.AddDays(1), 0);
            if (LicenseCodec.ReadCompany(Sign(test)) is null)
                throw new InvalidOperationException(
                    "The private key does not match LicensePublicKey.Pem in Marilog.Kernel. " +
                    "Paste the public key printed by generate-keys into LicensePublicKey.cs and rebuild.");
        }

        public void Dispose() => _key.Dispose();
    }
}