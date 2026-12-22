using Marilog.Kernel.Licensing;
using Marilog.LicenseServer.Services;

namespace Marilog.LicenseServer.Data
{
    /// <summary>A customer with a fixed yearly subscription. Ships are not limited.</summary>
    public class Company
    {
        public int Id { get; private set; }
        public string Name { get; private set; } = null!;
        public LicenseEdition Edition { get; private set; }      // in the signed license; Server for rows made before
        public DateOnly ExpiresOn { get; private set; }          // last valid day (UTC)
        public int OfficeGraceDays { get; private set; }
        public int ShipGraceDays { get; private set; }
        public bool IsActive { get; private set; }
        public string? Notes { get; private set; }
        public bool IsTrial { get; private set; }               // from portal registration; false after the first Renew
        public string? ActivationCode { get; private set; }      // XXXX-XXXX-XXXX-XXXX until used
        public DateTime? ActivationCodeExpiresAtUtc { get; private set; }
        public string? CompanyKeyHash { get; private set; }      // SHA-256 of the office key
        public DateTime? ActivatedAtUtc { get; private set; }

        public DateTime? LastSeenAtUtc { get; private set; }
        public string? LastSeenVersion { get; private set; }
        public DateTime CreatedAtUtc { get; private set; }

        // Marilog Server's HTTPS address: HostName (wka-ocean.marilog.app) → LocalIp in DNS, with its certificate.
        public string? HostName { get; private set; }
        public string? LocalIp { get; private set; }
        public string? CertificatePem { get; private set; }
        public string? CertificateKeyPem { get; private set; }
        public DateTime? CertificateExpiresAtUtc { get; private set; }
        public List<IssuedShipLicense> Ships { get; private set; } = [];

        private Company() { }

        public DateTime ExpiresAtUtc => ExpiresOn.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
        public bool IsActivated => CompanyKeyHash is not null;

        public static Company Create(string name, LicenseEdition edition, DateOnly expiresOn, int officeGraceDays,
            int shipGraceDays, string? notes, DateTime nowUtc)
        {
            var company = new Company { IsActive = true, CreatedAtUtc = nowUtc };
            company.Update(name, edition, expiresOn, officeGraceDays, shipGraceDays, notes);
            company.NewActivationCode(nowUtc);
            return company;
        }
        /// <summary>Made when a portal customer verifies the email: full program for the trial days.</summary>
        public static Company CreateTrial(string name, int trialDays, string? notes, DateTime nowUtc)
        {
            var company = Create(name, LicenseEdition.Server, DateOnly.FromDateTime(nowUtc).AddDays(trialDays),
                LicenseRules.DefaultOfficeGraceDays, LicenseRules.DefaultShipGraceDays, notes, nowUtc);
            company.IsTrial = true;
            return company;
        }
        public void Update(string name, LicenseEdition edition, DateOnly expiresOn, int officeGraceDays,
            int shipGraceDays, string? notes)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            if (name.Trim().Length > 200) throw new ArgumentException("The name is longer than 200 characters.");
            if (!Enum.IsDefined(edition)) throw new ArgumentException("Unknown edition.");
            if (officeGraceDays is < 0 or > LicenseRules.MaxGraceDays || shipGraceDays is < 0 or > LicenseRules.MaxGraceDays)
                throw new ArgumentException($"Grace days must be between 0 and {LicenseRules.MaxGraceDays}.");

            Name = name.Trim();
            Edition = edition;
            ExpiresOn = expiresOn;
            OfficeGraceDays = officeGraceDays;
            ShipGraceDays = shipGraceDays;
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        }

        /// <summary>
        /// One more year. Renewed before expiry or within the grace days → continues from the old date,
        /// so the yearly date stays fixed. Renewed later → starts from today.
        /// </summary>
        public DateOnly Renew(DateTime nowUtc)
        {
            var today = DateOnly.FromDateTime(nowUtc);
            var from = ExpiresOn >= today.AddDays(-OfficeGraceDays) ? ExpiresOn : today;
            ExpiresOn = from.AddYears(1);
            IsTrial = false;   // paid from now on
            return ExpiresOn;
        }
        /// <summary>
        /// New one-time code, valid 7 days. The current office key stops working at once:
        /// the office turns read only at its next hourly refresh.
        /// </summary>
        public string NewActivationCode(DateTime nowUtc)
        {
            ActivationCode = Secrets.NewActivationCode();
            ActivationCodeExpiresAtUtc = nowUtc.AddDays(7);
            CompanyKeyHash = null;
            return ActivationCode;
        }

        public bool CanActivate(DateTime nowUtc) =>
            IsActive && ActivationCode is not null && ActivationCodeExpiresAtUtc > nowUtc;

        public void Activate(string companyKeyHash, string? appVersion, DateTime nowUtc)
        {
            if (!CanActivate(nowUtc)) throw new InvalidOperationException("This company cannot be activated now.");

            CompanyKeyHash = companyKeyHash;
            ActivationCode = null;
            ActivationCodeExpiresAtUtc = null;
            ActivatedAtUtc = nowUtc;
            Touch(appVersion, nowUtc);
        }

        /// <summary>Every refresh: a new key replaces the old one, so a copy still holding the old key is refused.</summary>
        public void ReplaceKey(string companyKeyHash, string? appVersion, DateTime nowUtc)
        {
            CompanyKeyHash = companyKeyHash;
            Touch(appVersion, nowUtc);
        }
        public void Touch(string? appVersion, DateTime nowUtc)
        {
            LastSeenAtUtc = nowUtc;
            if (!string.IsNullOrWhiteSpace(appVersion))
                LastSeenVersion = appVersion.Trim()[..Math.Min(appVersion.Trim().Length, 50)];
        }

        /// <summary>Inactive → no renewal and no new ship licenses. The office turns read only after
        /// LicenseRules.OfficeOfflineDays without renewal; ship licenses already issued run to their date.</summary>
        public void SetActive(bool isActive) => IsActive = isActive;

        public void SetHttpsAddress(string hostName, string localIp)
        {
            HostName = hostName;
            LocalIp = localIp;
        }
        public void SetCertificate(string certificatePem, string keyPem, DateTime expiresAtUtc)
        {
            CertificatePem = certificatePem;
            CertificateKeyPem = keyPem;
            CertificateExpiresAtUtc = expiresAtUtc;
        }


        /// <summary>The admin changed the short name: the address and the certificate start again for the new name.</summary>
        public void ChangeHostName(string hostName)
        {
            HostName = hostName;
            LocalIp = null;
            CertificatePem = null;
            CertificateKeyPem = null;
            CertificateExpiresAtUtc = null;
        }
        public LicenseState GetState(DateTime nowUtc) => LicenseRules.GetState(ExpiresAtUtc, OfficeGraceDays, nowUtc);

        public CompanyLicense ToLicense(DateTime nowUtc) =>
            new(Id, Name, nowUtc, ExpiresAtUtc, OfficeGraceDays, Edition);

        public ShipLicense ToShipLicense(string imoNumber, string vesselName, string ownerCompanyName, string shipKey,
            DateTime nowUtc) =>
            new(Id, Name, ownerCompanyName, imoNumber, vesselName, shipKey, nowUtc, ExpiresAtUtc, ShipGraceDays);
    }
}