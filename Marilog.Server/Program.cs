using Marilog.Kernel;
using Marilog.Kernel.Licensing;
using Marilog.Presentation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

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

            var port = int.TryParse(builder.Configuration["Server:Port"], out var setPort) ? setPort : 80;
            var url = $"http://{Environment.MachineName.ToLowerInvariant()}:{port}/";
            builder.Configuration.AddInMemoryCollection(Settings(builder.Configuration, url));

            // Every address of this computer: staff reach it from their own computers.
            builder.WebHost.ConfigureKestrel(options => options.ListenAnyIP(port));

            builder.Host.UseWindowsService(options => options.ServiceName = "Marilog");

            // Migrations, the first data and the license run in here (MarilogApiHost.Build), as in Personal.
            var app = MarilogApiHost.Build(builder, web => WebClientHosting.Serve(web, WebClientFolder));
            app.Run();
        }

        /// <summary>The published Marilog.Web.Client, next to the exe (see PublishWebClient in the csproj).</summary>
        private static string WebClientFolder => Path.Combine(AppContext.BaseDirectory, "webclient", "wwwroot");

        private static Dictionary<string, string?> Settings(IConfiguration config, string url)
        {
            // SQL Server 2025 Express, installed with Marilog as the instance MARILOG.
            var sqlServer = config["Server:SqlServer"];
            if (string.IsNullOrWhiteSpace(sqlServer)) sqlServer = @".\MARILOG";

            var settings = MarilogDataSettings.Paths();
            settings["ConnectionStrings:DefaultConnection"] =
                $"Server={sqlServer};Database={MarilogPaths.DatabaseName};Integrated Security=True;TrustServerCertificate=True";
            settings["Database:Provider"] = "SqlServer";
            settings["DailyNotification:AppUrl"] = url;
            settings["Urls:Frontend"] = url;
            settings["Urls:Presentation"] = url;
            return settings;
        }
    }
}