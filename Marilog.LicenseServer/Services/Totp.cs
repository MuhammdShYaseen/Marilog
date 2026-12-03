using System.Security.Cryptography;

namespace Marilog.LicenseServer.Services
{
    /// <summary>
    /// RFC 6238 codes (30 seconds, 6 digits, SHA-1) — what Google / Microsoft Authenticator use.
    /// The secret is entered in the app by hand as a "setup key" (Base32).
    /// </summary>
    public static class Totp
    {
        private const int StepSeconds = 30;
        private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

        public static string NewSecret() => ToBase32(RandomNumberGenerator.GetBytes(20));

        public static long CurrentStep(DateTimeOffset now) => now.ToUnixTimeSeconds() / StepSeconds;

        /// <summary>
        /// Accepts the current step and one step on each side (clock drift).
        /// Returns the matched step, or null. A step at or before <paramref name="lastUsedStep"/> is refused,
        /// so a code can never be used twice.
        /// </summary>
        public static long? Verify(string secret, string? code, long lastUsedStep, DateTimeOffset now)
        {
            if (code is null || code.Trim().Length != 6 || !code.Trim().All(char.IsAsciiDigit)) return null;

            var key = FromBase32(secret);
            var current = CurrentStep(now);
            for (var step = current - 1; step <= current + 1; step++)
            {
                if (step <= lastUsedStep) continue;
                if (CryptographicOperations.FixedTimeEquals(
                        System.Text.Encoding.ASCII.GetBytes(Code(key, step)),
                        System.Text.Encoding.ASCII.GetBytes(code.Trim())))
                    return step;
            }
            return null;
        }

        /// <summary>For the authenticator app: otpauth://totp/Issuer:user?secret=...</summary>
        public static string SetupUri(string issuer, string userName, string secret) =>
            $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(userName)}" +
            $"?secret={secret}&issuer={Uri.EscapeDataString(issuer)}&digits=6&period={StepSeconds}";

        internal static string Code(byte[] key, long step)
        {
            Span<byte> counter = stackalloc byte[8];
            for (var i = 7; i >= 0; i--) { counter[i] = (byte)(step & 0xFF); step >>= 8; }

            var hash = HMACSHA1.HashData(key, counter);
            var offset = hash[^1] & 0x0F;
            var value = (hash[offset] & 0x7F) << 24 | hash[offset + 1] << 16 | hash[offset + 2] << 8 | hash[offset + 3];
            return (value % 1_000_000).ToString("D6");
        }

        private static string ToBase32(byte[] data)
        {
            var result = new System.Text.StringBuilder();
            int buffer = 0, bits = 0;
            foreach (var b in data)
            {
                buffer = buffer << 8 | b;
                bits += 8;
                while (bits >= 5)
                {
                    result.Append(Base32Alphabet[buffer >> (bits - 5) & 31]);
                    bits -= 5;
                }
            }
            if (bits > 0) result.Append(Base32Alphabet[buffer << (5 - bits) & 31]);
            return result.ToString();
        }

        private static byte[] FromBase32(string text)
        {
            var clean = text.Trim().TrimEnd('=').Replace(" ", string.Empty).ToUpperInvariant();
            var result = new List<byte>();
            int buffer = 0, bits = 0;
            foreach (var c in clean)
            {
                var index = Base32Alphabet.IndexOf(c);
                if (index < 0) throw new FormatException("Invalid Base32 character.");
                buffer = buffer << 5 | index;
                bits += 5;
                if (bits >= 8)
                {
                    result.Add((byte)(buffer >> (bits - 8) & 0xFF));
                    bits -= 8;
                }
            }
            return result.ToArray();
        }
    }
}