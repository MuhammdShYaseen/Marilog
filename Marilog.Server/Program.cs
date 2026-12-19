using Marilog.Kernel.Licensing;
using Marilog.Presentation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System.Security.Cryptography;

namespace Marilog.Server
{
    /// <summary>
    /// Marilog Server: the Marilog API (Marilog.Presentation, unchanged) on the office network.
    /// It serves the web pages from the same address, so staff open Marilog in their browsers.
    /// Installed, it runs as the Windows service "Marilog"; from Visual Studio it is a console program.
    /// </summary>
    public static class Program
    {
        public static void Main(string[] args)
        {
            // This program is Marilog Server: it takes Server licenses only (code, never a setting).
            ProgramEdition.Set(LicenseEdition.Server);

            ServerPaths.CreateAll();

            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                Args = args,
                // The API's own name: controllers are found in Marilog.Presentation, as in Personal.
                ApplicationName = typeof(MarilogApiHost).Assembly.GetName().Name,
                // A service starts in C:\Windows\System32: everything is read from the program folder.
                ContentRootPath = AppContext.BaseDirectory,
                EnvironmentName = Environments.Production
            });

            // Only the server's settings: nothing from environment variables or a stray appsettings.json.
            builder.Configuration.Sources.Clear();
            builder.Configuration.AddJsonFile(
                Path.Combine(AppContext.BaseDirectory, "server.settings.json"), optional: false);
            ServerPaths.Use(builder.Configuration["Server:DataFolder"]);
            ServerPaths.CreateAll();

            var port = builder.Configuration.GetValue("Server:Port", 80);
            var url = $"http://{Environment.MachineName.ToLowerInvariant()}:{port}/";
            builder.Configuration.AddInMemoryCollection(Settings(builder.Configuration, url));

            // Every address of this computer: staff reach it from their own computers.
            builder.WebHost.ConfigureKestrel(options => options.ListenAnyIP(port));

            builder.Host.UseWindowsService(options => options.ServiceName = "Marilog");

            // Migrations, the first data and the license run in here (MarilogApiHost.Build), as in Personal.
            var app = MarilogApiHost.Build(builder, web => WebClientHosting.Serve(web, ServerPaths.WebClient));
            app.Run();
        }

        // ── Settings: every path points into the data folder ─────────────────────────────

        private static Dictionary<string, string?> Settings(IConfiguration config, string url)
        {
            // SQL Server 2025 Express, installed with Marilog as the instance MARILOG.
            var sqlServer = config["Server:SqlServer"] ?? @".\MARILOG";
            var database = config["Server:Database"] ?? "Marilog";

            return new()
            {
                ["ConnectionStrings:DefaultConnection"] =
                    $"Server={sqlServer};Database={database};Integrated Security=True;TrustServerCertificate=True",
                ["Database:Provider"] = "SqlServer",
                ["FileStorage:BasePath"] = ServerPaths.Files,
                ["Backup:SqlServerStagingPath"] = ServerPaths.Backup,
                ["LogFiles:Directory"] = ServerPaths.Logs,
                ["DataProtection:KeysPath"] = ServerPaths.Keys,
                ["AuditSettings:FilePath"] = Path.Combine(ServerPaths.Config, "audit-settings.json"),
                ["DailyNotification:EmailSettingsFilePath"] = Path.Combine(ServerPaths.Config, "notification-email-settings.json"),
                ["DailyNotification:ScheduleFilePath"] = Path.Combine(ServerPaths.Config, "notification-schedule.json"),
                ["DailyNotification:AppUrl"] = url,
                ["MapTiles:StoragePath"] = ServerPaths.MapTiles,
                ["Urls:Frontend"] = url,
                ["Urls:Presentation"] = url,
                ["Encryption:Key"] = EncryptionKey()
            };
        }

        // One random key per installation, made on first run. It encrypts saved secrets (e-mail password).
        private static string EncryptionKey()
        {
            var file = Path.Combine(ServerPaths.Keys, "encryption.key");
            if (!File.Exists(file))
                File.WriteAllText(file, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
            return File.ReadAllText(file).Trim();
        }
    }
}