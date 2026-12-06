using System.Security.Cryptography;
using System.Text;

namespace Marilog.LicenseServer.Data
{
    /// <summary>
    /// Someone who registered on the portal. After the email is verified the customer gets a trial
    /// company (Company.IsTrial) with its activation code, and can download the programs.
    /// </summary>
    public class Customer
    {
        public const int MaxCodeAttempts = 5;
        public const int CodeMinutes = 15;

        public int Id { get; private set; }
        public string Email { get; private set; } = null!;          // lower case
        public string PasswordHash { get; private set; } = null!;
        public string CompanyName { get; private set; } = null!;    // as typed at registration
        public string ContactName { get; private set; } = null!;

        public DateTime? EmailVerifiedAtUtc { get; private set; }
        public string? VerificationCodeHash { get; private set; }
        public DateTime? VerificationExpiresAtUtc { get; private set; }
        public int VerificationAttempts { get; private set; }

        public int? CompanyId { get; private set; }
        public Company? Company { get; private set; }

        public DateTime CreatedAtUtc { get; private set; }
        public DateTime? LastLoginAtUtc { get; private set; }

        private Customer() { }

        public bool IsVerified => EmailVerifiedAtUtc is not null;

        public static string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();

        public static Customer Create(string email, string companyName, string contactName, DateTime nowUtc)
        {
            var customer = new Customer { CreatedAtUtc = nowUtc };
            customer.SetDetails(email, companyName, contactName);
            return customer;
        }

        /// <summary>Registering again before verifying replaces the details.</summary>
        public void SetDetails(string email, string companyName, string contactName)
        {
            if (IsVerified) throw new InvalidOperationException("This email is already registered.");

            var normalized = NormalizeEmail(email);
            if (normalized.Length is < 5 or > 200 || !normalized.Contains('@'))
                throw new ArgumentException("The email address is not valid.");
            ArgumentException.ThrowIfNullOrWhiteSpace(companyName);
            ArgumentException.ThrowIfNullOrWhiteSpace(contactName);
            if (companyName.Trim().Length > 200 || contactName.Trim().Length > 200)
                throw new ArgumentException("Names are limited to 200 characters.");

            Email = normalized;
            CompanyName = companyName.Trim();
            ContactName = contactName.Trim();
        }

        public void SetPasswordHash(string passwordHash) => PasswordHash = passwordHash;

        /// <summary>New 6-digit code (returned once, only its hash is kept).</summary>
        public string NewVerificationCode(DateTime nowUtc)
        {
            var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            VerificationCodeHash = HashCode(code);
            VerificationExpiresAtUtc = nowUtc.AddMinutes(CodeMinutes);
            VerificationAttempts = 0;
            return code;
        }

        /// <summary>True when the code is right; counts the attempt otherwise.</summary>
        public bool CheckVerificationCode(string? code, DateTime nowUtc)
        {
            if (IsVerified) return true;
            if (VerificationCodeHash is null || VerificationExpiresAtUtc < nowUtc || VerificationAttempts >= MaxCodeAttempts)
                return false;

            var ok = CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(HashCode((code ?? string.Empty).Trim())),
                Encoding.ASCII.GetBytes(VerificationCodeHash));

            if (!ok) VerificationAttempts++;
            return ok;
        }

        public void Verified(int companyId, DateTime nowUtc)
        {
            EmailVerifiedAtUtc = nowUtc;
            CompanyId = companyId;
            VerificationCodeHash = null;
            VerificationExpiresAtUtc = null;
            VerificationAttempts = 0;
        }

        public void SignedIn(DateTime nowUtc) => LastLoginAtUtc = nowUtc;

        private string HashCode(string code) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{Email}|{code}")));
    }
}