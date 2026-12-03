using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Marilog.LicenseServer.Services
{
    /// <summary>Random codes and keys. Nothing here is stored in plain text except the activation code.</summary>
    public static class Secrets
    {
        // Same alphabet as ShipUnlockRules: no I, O, 0, 1 — easy to read over the phone.
        private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        /// <summary>XXXX-XXXX-XXXX-XXXX, used once by the office to activate.</summary>
        public static string NewActivationCode()
        {
            var bytes = RandomNumberGenerator.GetBytes(16);
            var chars = bytes.Select(b => Alphabet[b % Alphabet.Length]).ToArray();   // 256 % 32 == 0 → no bias
            var code = new string(chars);
            return $"{code[..4]}-{code[4..8]}-{code[8..12]}-{code[12..]}";
        }

        /// <summary>"abcd efgh-..." → "ABCD-EFGH-...", or null when it cannot be an activation code.</summary>
        public static string? FormatActivationCode(string? code)
        {
            var clean = (code ?? string.Empty).Replace("-", string.Empty).Replace(" ", string.Empty).Trim().ToUpperInvariant();
            if (clean.Length != 16 || !clean.All(Alphabet.Contains)) return null;
            return $"{clean[..4]}-{clean[4..8]}-{clean[8..12]}-{clean[12..]}";
        }

        /// <summary>The office's permanent key (256 bits). Shown once, only its hash is kept.</summary>
        public static string NewCompanyKey() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

        /// <summary>A random 256-bit key needs no salt or slow hash: SHA-256 is enough and allows lookup.</summary>
        public static string Hash(string companyKey) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(companyKey.Trim())));
    }
}