using System.Security.Cryptography;
using Marilog.LicenseServer.Data;
using Marilog.LicenseServer.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Marilog.LicenseServer.Cli
{
    /// <summary>
    /// One-time jobs run on the server itself, never from the web:
    ///   generate-keys &lt;folder&gt;   the signing key pair
    ///   create-admin &lt;user&gt;      a panel user; for an existing user: new password + new authenticator
    /// </summary>
    public static class AdminCommands
    {
        private const string Issuer = "Marilog License Server";

        public static void GenerateKeys(string[] args)
        {
            if (args.Length < 2)
            {
                Console.WriteLine("Usage: generate-keys <folder outside the project>");
                return;
            }

            Directory.CreateDirectory(args[1]);
            var path = Path.GetFullPath(Path.Combine(args[1], "license-private.pem"));
            if (File.Exists(path))
            {
                Console.WriteLine($"{path} already exists. Nothing was changed.");
                Console.WriteLine("A new key would make every license already issued invalid.");
                return;
            }

            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            File.WriteAllText(path, key.ExportPkcs8PrivateKeyPem());
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);

            Console.WriteLine($"Private key written to: {path}");
            Console.WriteLine("  • Set Licensing:PrivateKeyPath to this path (environment variable Licensing__PrivateKeyPath).");
            Console.WriteLine("  • Keep an offline copy. Never put it in the repository.");
            Console.WriteLine();
            Console.WriteLine("Paste this public key into Marilog.Kernel/Licensing/LicensePublicKey.cs and rebuild:");
            Console.WriteLine();
            Console.WriteLine(key.ExportSubjectPublicKeyInfoPem());
        }

        public static async Task CreateAdminAsync(IServiceProvider services, string[] args)
        {
            if (args.Length < 2)
            {
                Console.WriteLine("Usage: create-admin <user name>");
                return;
            }

            var userName = args[1].Trim();
            var password = ReadPassword("Password (12 characters at least): ");
            if (password.Length < 12)
            {
                Console.WriteLine("The password is shorter than 12 characters. Nothing was changed.");
                return;
            }
            if (ReadPassword("Repeat the password: ") != password)
            {
                Console.WriteLine("The passwords are not the same. Nothing was changed.");
                return;
            }

            var dbFactory = services.GetRequiredService<IDbContextFactory<LicenseDbContext>>();
            await using var db = await dbFactory.CreateDbContextAsync();

            var user = await db.AdminUsers.FirstOrDefaultAsync(x => x.UserName == userName);
            var isNew = user is null;
            user ??= AdminUser.Create(userName, DateTime.UtcNow);

            var secret = Totp.NewSecret();
            user.Reset(new PasswordHasher<AdminUser>().HashPassword(user, password), secret);
            if (isNew) db.AdminUsers.Add(user);
            await db.SaveChangesAsync();

            Console.WriteLine();
            Console.WriteLine(isNew ? $"User '{userName}' created." : $"User '{userName}': password and authenticator replaced.");
            Console.WriteLine("In Google or Microsoft Authenticator choose \"Enter a setup key\" and type:");
            Console.WriteLine();
            Console.WriteLine("  " + string.Join(' ', secret.Chunk(4).Select(c => new string(c))));
            Console.WriteLine();
            Console.WriteLine("Or open this link on the phone: " + Totp.SetupUri(Issuer, userName, secret));
        }

        private static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            if (Console.IsInputRedirected) return Console.ReadLine() ?? string.Empty;

            var chars = new List<char>();
            while (true)
            {
                var key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Enter) break;
                if (key.Key == ConsoleKey.Backspace) { if (chars.Count > 0) chars.RemoveAt(chars.Count - 1); continue; }
                if (!char.IsControl(key.KeyChar)) chars.Add(key.KeyChar);
            }
            Console.WriteLine();
            return new string(chars.ToArray());
        }
    }
}