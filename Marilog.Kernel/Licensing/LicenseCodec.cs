using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Marilog.Kernel.Licensing
{
    /// <summary>
    /// License text = PREFIX.payload.signature (base64url).
    /// The prefix is part of the signed data, so a company license can never be used as a ship license.
    /// Signing needs the private key (server only); reading needs only the public key built into the programs.
    /// </summary>
    public static class LicenseCodec
    {
        private const string CompanyPrefix = "MLC1";
        private const string ShipPrefix = "MLS1";
        private const string NoSignature = "UNSIGNED";

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public static string Sign(CompanyLicense license, ECDsa privateKey) => Sign(CompanyPrefix, license, privateKey);
        public static string Sign(ShipLicense license, ECDsa privateKey) => Sign(ShipPrefix, license, privateKey);

        /// <summary>
        /// Builds without protection only (LicenseSwitch.RunWithoutLicense): a ship license made by the office
        /// itself, without the license server. A protected ship program never accepts it.
        /// </summary>
        public static string Unsigned(ShipLicense license) =>
            ShipPrefix + "." + Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(license, Json)) + "." + NoSignature;

        /// <summary>Null when the text is not a genuine company license.</summary>
        public static CompanyLicense? ReadCompany(string? text) => Read<CompanyLicense>(CompanyPrefix, text);

        /// <summary>Null when the text is not a genuine ship license.</summary>
        public static ShipLicense? ReadShip(string? text) => Read<ShipLicense>(ShipPrefix, text);

        private static string Sign<T>(string prefix, T payload, ECDsa privateKey)
        {
            var body = prefix + "." + Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(payload, Json));
            var signature = privateKey.SignData(Encoding.ASCII.GetBytes(body), HashAlgorithmName.SHA256);
            return body + "." + Base64Url.EncodeToString(signature);
        }

        private static T? Read<T>(string prefix, string? text) where T : class
        {
            if (string.IsNullOrWhiteSpace(text)) return null;

            // Pasted from an email: line breaks and spaces may have been added.
            var clean = string.Concat(text.Where(c => !char.IsWhiteSpace(c)));
            var parts = clean.Split('.');
            if (parts.Length != 3 || parts[0] != prefix) return null;

            try
            {
                if (parts[2] == NoSignature)
                    return LicenseSwitch.RunWithoutLicense && prefix == ShipPrefix
                        ? JsonSerializer.Deserialize<T>(Base64Url.DecodeFromChars(parts[1]), Json)
                        : null;

                var signature = Base64Url.DecodeFromChars(parts[2]);
                using var publicKey = LicensePublicKey.Create();
                var body = Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]);
                if (!publicKey.VerifyData(body, signature, HashAlgorithmName.SHA256)) return null;

                return JsonSerializer.Deserialize<T>(Base64Url.DecodeFromChars(parts[1]), Json);
            }
            catch (Exception ex) when (ex is FormatException or JsonException or ArgumentException or CryptographicException)
            {
                return null;
            }
        }
    }
}