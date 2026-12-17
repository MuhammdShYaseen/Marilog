using System.Buffers.Text;
using System.Security.Cryptography;

namespace Marilog.Domain.Entities.SystemEntities
{
    /// <summary>
    /// One row: this installation's license and the company's unlock secret for the ship program.
    /// Not an Entity on purpose: no audit log (it holds keys), no permissions, no soft delete.
    /// </summary>
    public class ProductLicense
    {
        public int Id { get; private set; }

        /// <summary>Signed company license from the license server (LicenseCodec text). Null until activated.</summary>
        public string? LicenseText { get; private set; }

        /// <summary>This installation's key on the license server. Changes on every refresh. Null until activated.</summary>
        public string? CompanyKey { get; private set; }

        /// <summary>Source of every ship key (ShipUnlockRules.ShipKey). Made once, never changes.</summary>
        public string UnlockSecret { get; private set; } = null!;

        /// <summary>Latest time this program ran — a later date going backwards means the clock was turned back.</summary>
        public DateTime LastSeenUtc { get; private set; }

        /// <summary>Last successful answer from the license server.</summary>
        public DateTime? LastRefreshUtc { get; private set; }

        private ProductLicense() { }

        public static ProductLicense Create(DateTime nowUtc) =>
            new()
            {
                UnlockSecret = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32)),
                LastSeenUtc = nowUtc
            };

        public void SetActivation(string companyKey, string licenseText, DateTime nowUtc)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(companyKey);
            CompanyKey = companyKey;
            SetLicense(licenseText, nowUtc);
        }

        public void SetLicense(string licenseText, DateTime nowUtc)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(licenseText);
            LicenseText = licenseText;
            LastRefreshUtc = nowUtc;
            Seen(nowUtc);
        }

        /// <summary>The license server refused the key (used elsewhere, or a new code was issued): back to "not activated".</summary>
        public void Deactivate()
        {
            LicenseText = null;
            CompanyKey = null;
        }

        /// <summary>Moves forward only: turning the clock back never lowers it.</summary>
        public void Seen(DateTime nowUtc)
        {
            if (nowUtc > LastSeenUtc) LastSeenUtc = nowUtc;
        }
    }
}