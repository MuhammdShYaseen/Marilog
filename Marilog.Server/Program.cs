using Marilog.Kernel;
using Marilog.Kernel.Licensing;
using Marilog.Presentation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Https;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Net.Security;

namespace Marilog.Server
{
    /// <summary>
    /// Marilog Server: the Marilog API (Marilog.Presentation, unchanged) on the office network.
    /// It serves the web pages from the same address, so staff open Marilog in their browsers.
    /// HTTPS: https://<company>.marilog.app, with a certificate from the license server (HttpsCertificateJob).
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
            var httpsPort = int.TryParse(builder.Configuration["Server:HttpsPort"], out var setHttpsPort) ? setHttpsPort : 443;
            var httpsPortPart = httpsPort == 443 ? "" : $":{httpsPort}";

            // The HTTPS name and certificate come from the license server; until then HTTP only.
            var https = new HttpsCertificate();
            builder.Services.AddSingleton(https);
            builder.Services.AddHostedService<HttpsCertificateJob>();

            var url = https.Host is { } host
                ? $"https://{host}{httpsPortPart}/"
                : $"http://{Environment.MachineName.ToLowerInvariant()}:{port}/";
            builder.Configuration.AddInMemoryCollection(Settings(builder.Configuration, url));

            builder.WebHost.ConfigureKestrel(options =>
            {
                // Every address of this computer: staff reach it from their own computers.
                options.ListenAnyIP(port);
                // HTTPS with the certificate of the moment, so a renewal needs no restart.
                // No certificate yet: HTTPS connections are refused and HTTP works.
                options.ListenAnyIP(httpsPort, listen => listen.UseHttps(new TlsHandshakeCallbackOptions
                {
                    OnConnection = _ => ValueTask.FromResult(new SslServerAuthenticationOptions
                    {
                        ServerCertificateContext = https.Context
                            ?? throw new InvalidOperationException("Marilog has no HTTPS certificate yet.")
                    })
                }));
            });

            builder.Host.UseWindowsService(options => options.ServiceName = "Marilog");

            // Migrations, the first data and the license run in here (MarilogApiHost.Build), as in Personal.
            var app = MarilogApiHost.Build(builder, web =>
            {
                // Once a certificate is in use, every HTTP address (http://server, an IP) goes to the HTTPS name — except from this PC itself (127.0.0.1/localhost).
                web.Use(async (context, next) =>
                {
                    var fromThisPc = context.Connection.RemoteIpAddress is { } ip && System.Net.IPAddress.IsLoopback(ip);
                    if (!context.Request.IsHttps && !fromThisPc && https.Host is { } httpsHost)
                    {
                        context.Response.Redirect(
                            $"https://{httpsHost}{httpsPortPart}{context.Request.PathBase}{context.Request.Path}{context.Request.QueryString}",
                            permanent: false, preserveMethod: true);
                        return;
                    }
                    await next();
                });

                WebClientHosting.Serve(web, WebClientFolder);
            });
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