using System.IO;

namespace Marilog.Personal
{
    /// <summary>
    /// Personal's own folders only. The data itself is in C:\Marilog (Marilog.Kernel.MarilogPaths),
    /// as in every Marilog program.
    /// </summary>
    public static class PersonalPaths
    {
        /// <summary>WebView2's browser profile (cache, cookies): per Windows user, not Marilog data.</summary>
        public static readonly string WebView2 = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Marilog", "WebView2");

        /// <summary>The published Marilog.Web.Client, next to the exe (see PublishWebClient in the csproj).</summary>
        public static string WebClient => Path.Combine(AppContext.BaseDirectory, "webclient", "wwwroot");

        public static void CreateAll() => Directory.CreateDirectory(WebView2);
    }
}