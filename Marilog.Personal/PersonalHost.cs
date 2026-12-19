using Marilog.Kernel.Licensing;
using Marilog.Presentation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace Marilog.Personal
{
    /// <summary>
    /// Runs the Marilog API (Marilog.Presentation, unchanged) inside this program, on 127.0.0.1 only,
    /// and serves the web pages from the same address. Same code as the server: same sign-in,
    /// permissions, license guard, audit and background jobs.
    /// </summary>
    public sealed class PersonalHost
    {
        // A fixed port keeps the browser cache between runs (it is per address). Another one if taken.
        private const int PreferredPort = 51780;
        private const string LocalDbServer = @"(localdb)\MSSQLLocalDB";
        private const string DatabaseName = "MarilogPersonal";

        private static string ConnectionString(string database) =>
            $"Server={LocalDbServer};Database={database};Integrated Security=True;TrustServerCertificate=True";

        private WebApplication? _app;

        /// <summary>Starts the API and returns the address to open.</summary>
        public async Task<string> StartAsync(IProgress<string> progress)
        {
            // This program is Marilog Personal: it takes Personal and Academic licenses (code, never a setting).
            ProgramEdition.Set(LicenseEdition.Personal);

            PersonalPaths.CreateAll();

            progress.Report("Preparing the database…");
            EnsureDatabase();

            var port = PickPort();
            var url = $"http://127.0.0.1:{port}/";

            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                // The API's own name: controllers are found in Marilog.Presentation, as on the server.
                ApplicationName = typeof(MarilogApiHost).Assembly.GetName().Name,
                ContentRootPath = AppContext.BaseDirectory,
                EnvironmentName = Environments.Production
            });

            // Only Personal's settings: nothing from environment variables or a stray appsettings.json.
            builder.Configuration.Sources.Clear();
            builder.Configuration
                .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "personal.settings.json"), optional: false)
                .AddInMemoryCollection(Settings(url));

            builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, port));

            // Migrations, the first data and the license run in here (MarilogApiHost.Build).
            progress.Report("Updating the database…");
            _app = MarilogApiHost.Build(builder, app => WebClientHosting.Serve(app, PersonalPaths.WebClient));

            progress.Report("Starting Marilog…");
            await _app.StartAsync();
            return url;
        }

        public async Task StopAsync()
        {
            if (_app is null) return;
            await _app.StopAsync();
            await _app.DisposeAsync();
            _app = null;
        }

        // ── Settings: every path points into the data folder ─────────────────────────────

        private static Dictionary<string, string?> Settings(string url) => new()
        {
            ["ConnectionStrings:DefaultConnection"] = ConnectionString(DatabaseName),
            ["Database:Provider"] = "SqlServer",
            ["FileStorage:BasePath"] = PersonalPaths.Files,
            ["Backup:SqlServerStagingPath"] = PersonalPaths.Backup,
            ["LogFiles:Directory"] = PersonalPaths.Logs,
            ["DataProtection:KeysPath"] = PersonalPaths.Keys,
            ["AuditSettings:FilePath"] = Path.Combine(PersonalPaths.Config, "audit-settings.json"),
            ["DailyNotification:EmailSettingsFilePath"] = Path.Combine(PersonalPaths.Config, "notification-email-settings.json"),
            ["DailyNotification:ScheduleFilePath"] = Path.Combine(PersonalPaths.Config, "notification-schedule.json"),
            ["DailyNotification:AppUrl"] = url,
            ["MapTiles:StoragePath"] = PersonalPaths.MapTiles,
            ["Urls:Frontend"] = url,
            ["Urls:Presentation"] = url,
            ["Encryption:Key"] = EncryptionKey(),
            ["Auth:StaySignedIn"] = "true"
        };

        // One random key per installation, made on first run. It encrypts saved secrets (e-mail password).
        private static string EncryptionKey()
        {
            var file = Path.Combine(PersonalPaths.Keys, "encryption.key");
            if (!File.Exists(file))
                File.WriteAllText(file, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
            return File.ReadAllText(file).Trim();
        }

        // ── Database: created with its files in the data folder (not LocalDB's default place) ──

        private static void EnsureDatabase()
        {
            var mdf = Path.Combine(PersonalPaths.Database, DatabaseName + ".mdf").Replace("'", "''");
            var ldf = Path.Combine(PersonalPaths.Database, DatabaseName + "_log.ldf").Replace("'", "''");

            // Files there but LocalDB doesn't know the database (LocalDB reinstalled): attach them.
            var create = File.Exists(Path.Combine(PersonalPaths.Database, DatabaseName + ".mdf"))
                ? $"CREATE DATABASE [{DatabaseName}] ON (FILENAME = N'{mdf}'), (FILENAME = N'{ldf}') FOR ATTACH"
                : $"CREATE DATABASE [{DatabaseName}] ON (NAME = N'{DatabaseName}', FILENAME = N'{mdf}') " +
                  $"LOG ON (NAME = N'{DatabaseName}_log', FILENAME = N'{ldf}')";

            using var connection = new SqlConnection(ConnectionString("master"));
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = $"IF DB_ID(N'{DatabaseName}') IS NULL {create}";
            command.ExecuteNonQuery();
            // Migrations, the admin and the first data then run in MarilogApiHost, as on the server.
        }

        // ── Port ─────────────────────────────────────────────────────────────────────────

        private static int PickPort()
        {
            if (IsFree(PreferredPort)) return PreferredPort;

            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        private static bool IsFree(int port)
        {
            try
            {
                var listener = new TcpListener(IPAddress.Loopback, port);
                listener.Start();
                listener.Stop();
                return true;
            }
            catch (SocketException)
            {
                return false;
            }
        }
    }
}