using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using Marilog.Infrastructure.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace Marilog.Presentation.Claude
{
    /// <summary>
    /// One personal key per user, stored in Identity's own table (AspNetUserTokens), so there is no migration.
    /// The key is "mlg_" + the user's id + 32 random bytes. The table holds "hash|created|security stamp", never the key.
    /// The stamp changes when the password is reset or the user is deactivated, so the key stops working then too.
    /// </summary>
    public sealed class ClaudeKeys(UserManager<User> userManager)
    {
        private const string Provider = "Marilog.Claude";
        private const string TokenName = "Key";
        private const string Prefix = "mlg_";
        private const int IdBytes = 16;
        private const int SecretBytes = 32;

        // Shown on the Connect Claude page only, so it is kept in memory and starts empty with Marilog.
        private static readonly ConcurrentDictionary<Guid, DateTime> LastUsed = new();

        public async Task<string> CreateAsync(User user)
        {
            var bytes = new byte[IdBytes + SecretBytes];
            user.Id.TryWriteBytes(bytes);
            RandomNumberGenerator.Fill(bytes.AsSpan(IdBytes));

            var key = Prefix + WebEncoders.Base64UrlEncode(bytes);
            var created = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

            Check(await userManager.SetAuthenticationTokenAsync(
                user, Provider, TokenName, $"{Hash(bytes)}|{created}|{user.SecurityStamp}"));
            LastUsed.TryRemove(user.Id, out _);
            return key;
        }

        public async Task RevokeAsync(User user)
        {
            Check(await userManager.RemoveAuthenticationTokenAsync(user, Provider, TokenName));
            LastUsed.TryRemove(user.Id, out _);
        }

        public DateTime? GetLastUsedAt(User user) => LastUsed.TryGetValue(user.Id, out var at) ? at : null;

        /// <summary>When the user's working key was made; null when there is none.</summary>
        public async Task<DateTime?> GetCreatedAtAsync(User user)
            => (await ReadAsync(user))?.CreatedAt;

        /// <summary>The active user this key belongs to; null when the key is not valid.</summary>
        public async Task<User?> FindUserAsync(string key)
        {
            if (!TryDecode(key, out var bytes)) return null;

            var user = await userManager.FindByIdAsync(new Guid(bytes.AsSpan(0, IdBytes)).ToString());
            if (user is not { IsActive: true }) return null;

            var stored = await ReadAsync(user);
            if (stored is null) return null;

            if (!CryptographicOperations.FixedTimeEquals(Convert.FromHexString(stored.Value.Hash), SHA256.HashData(bytes)))
                return null;

            LastUsed[user.Id] = DateTime.UtcNow;
            return user;
        }

        private async Task<(string Hash, DateTime CreatedAt)?> ReadAsync(User user)
        {
            var parts = (await userManager.GetAuthenticationTokenAsync(user, Provider, TokenName))?.Split('|', 3);
            if (parts is not { Length: 3 } || parts[2] != user.SecurityStamp) return null;

            return (parts[0], DateTime.Parse(parts[1], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));
        }

        private static bool TryDecode(string key, out byte[] bytes)
        {
            bytes = [];
            if (!key.StartsWith(Prefix, StringComparison.Ordinal)) return false;

            try
            {
                bytes = WebEncoders.Base64UrlDecode(key[Prefix.Length..]);
            }
            catch (FormatException)
            {
                return false;
            }
            return bytes.Length == IdBytes + SecretBytes;
        }

        private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

        private static void Check(IdentityResult result)
        {
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
