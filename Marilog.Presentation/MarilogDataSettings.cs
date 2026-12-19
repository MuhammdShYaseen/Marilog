using Marilog.Kernel;
using System.Security.Cryptography;

namespace Marilog.Presentation
{
    /// <summary>
    /// The data settings of every office program (Visual Studio, Server, Personal): everything in C:\Marilog,
    /// with the same file names, and one encryption key per computer in Keys\encryption.key.
    /// </summary>
    public static class MarilogDataSettings
    {
        public static Dictionary<string, string?> Paths()
        {
            MarilogPaths.CreateOfficeFolders();

            return new()
            {
                ["FileStorage:BasePath"] = MarilogPaths.Files,
                ["Backup:SqlServerStagingPath"] = MarilogPaths.Backup,
                ["LogFiles:Directory"] = MarilogPaths.Logs,
                ["DataProtection:KeysPath"] = MarilogPaths.Keys,
                ["AuditSettings:FilePath"] = Path.Combine(MarilogPaths.Config, "audit-settings.json"),
                ["DailyNotification:EmailSettingsFilePath"] = Path.Combine(MarilogPaths.Config, "notification-email-settings.json"),
                ["DailyNotification:ScheduleFilePath"] = Path.Combine(MarilogPaths.Config, "notification-schedule.json"),
                ["MapTiles:StoragePath"] = MarilogPaths.MapTiles,
                ["Encryption:Key"] = EncryptionKey()
            };
        }

        // Made on first run, then never changed: it encrypts saved secrets (e-mail password, AI keys).
        private static string EncryptionKey()
        {
            var file = Path.Combine(MarilogPaths.Keys, "encryption.key");
            if (!File.Exists(file))
                File.WriteAllText(file, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
            return File.ReadAllText(file).Trim();
        }
    }
}