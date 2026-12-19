namespace Marilog.Server
{
    /// <summary>
    /// Where Marilog Server keeps its data: C:\ProgramData\Marilog, for the whole computer
    /// (a Windows service has no user profile). Outside the program folder: an update
    /// replaces that folder, and the data must survive it.
    /// </summary>
    public static class ServerPaths
    {
        /// <summary>C:\Marilog unless server.settings.json sets Server:DataFolder (another drive, for example).</summary>
        public static string Root { get; private set; } = @"C:\Marilog";

        public static void Use(string? dataFolder)
        {
            if (!string.IsNullOrWhiteSpace(dataFolder)) Root = dataFolder;
        }

        public static string Files => Path.Combine(Root, "Files");
        public static string Backup => Path.Combine(Root, "Backup");
        public static string Logs => Path.Combine(Root, "Logs");
        public static string Keys => Path.Combine(Root, "Keys");
        public static string Config => Path.Combine(Root, "Config");
        public static string MapTiles => Path.Combine(Root, "MapTiles");

        /// <summary>The published Marilog.Web.Client, next to the exe (see PublishWebClient in the csproj).</summary>
        public static string WebClient => Path.Combine(AppContext.BaseDirectory, "webclient", "wwwroot");

        public static void CreateAll()
        {
            foreach (var folder in new[] { Files, Backup, Logs, Keys, Config, MapTiles })
                Directory.CreateDirectory(folder);
        }
    }
}