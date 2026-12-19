using Marilog.Kernel;

namespace Marilog.Presentation
{
    /// <summary>
    /// The data settings of every office program (Visual Studio, Server, Personal): everything in C:\Marilog,
    /// with the same file names. The encryption key comes from this computer's hardware (MachineKey).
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
                ["Encryption:Key"] = MachineKey.Compute()
            };
        }
    }
}