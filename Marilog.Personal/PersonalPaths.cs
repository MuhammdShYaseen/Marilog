using System.IO;

namespace Marilog.Personal
{
    /// <summary>
    /// Where Personal keeps its data. Outside the program folder: Velopack replaces that folder on
    /// every update and deletes it on uninstall; the data must survive both.
    /// </summary>
    public static class PersonalPaths
    {
        public static readonly string Root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MarilogPersonalData");

        public static string Database => Path.Combine(Root, "Db");
        public static string Files => Path.Combine(Root, "Files");
        public static string Backup => Path.Combine(Root, "Backup");
        public static string Logs => Path.Combine(Root, "Logs");
        public static string Keys => Path.Combine(Root, "Keys");
        public static string Config => Path.Combine(Root, "Config");
        public static string MapTiles => Path.Combine(Root, "MapTiles");
        public static string WebView2 => Path.Combine(Root, "WebView2");

        /// <summary>The published Marilog.Web.Client, next to the exe (see PublishWebClient in the csproj).</summary>
        public static string WebClient => Path.Combine(AppContext.BaseDirectory, "webclient", "wwwroot");

        public static void CreateAll()
        {
            foreach (var folder in new[] { Database, Files, Backup, Logs, Keys, Config, MapTiles, WebView2 })
                Directory.CreateDirectory(folder);
        }
    }
}