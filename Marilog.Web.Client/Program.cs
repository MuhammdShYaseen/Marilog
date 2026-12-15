using Marilog.Client.Extensions;
using Marilog.Contracts.Options;
using Marilog.Shared.UI.Extensions;
using Marilog.Web.Client.Http;
using Marilog.Web.UI.Auth;
using Marilog.Web.UI.Extensions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
namespace Marilog.Web.Client
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebAssemblyHostBuilder.CreateDefault(args);

            var apiPort = builder.Configuration["ApiSettings:Port"] ?? "5001";
            var host = builder.HostEnvironment.BaseAddress;
            var uri = new Uri(host);

            string apiBase;

            if (builder.Configuration["ApiSettings:SameOrigin"] == "true")
            {
                // Served by the API itself (Marilog Personal): the API is on this same address.
                apiBase = host;
            }
            else if (uri.Host.Contains(".devtunnels.ms"))
            {
                // Dev Tunnel: استبدل الـ port في الـ subdomain
                // من: m7bcrg1w-5003.euw.devtunnels.ms
                // إلى: m7bcrg1w-5001.euw.devtunnels.ms
                var newHost = System.Text.RegularExpressions.Regex.Replace(
                    uri.Host,
                    @"-\d+\.",
                    $"-{apiPort}."
                );
                apiBase = $"{uri.Scheme}://{newHost}/";
            }
            else
            {
                // Local: استخدم نفس host مع port مختلف
                apiBase = $"{uri.Scheme}://{uri.Host}:{apiPort}/";
            }

            // Sign-in session (cookies) — specific to the web.
            builder.Services.AddScoped<AuthSessionEvents>();
            builder.Services.AddScoped<CookieAuthStateProvider>();
            builder.Services.AddScoped<AuthenticationStateProvider>(
                sp => sp.GetRequiredService<CookieAuthStateProvider>());
            builder.Services.AddScoped<CookieHandler>();
            builder.Services.AddScoped(sp =>
            {
                var handler = sp.GetRequiredService<CookieHandler>();
                handler.InnerHandler = new HttpClientHandler();
                return new HttpClient(handler) { BaseAddress = new Uri(apiBase) };
            });

            builder.Services.AddMarilogClientService();   // Contracts services over HTTP
            builder.Services.AddMarilogUI();
            builder.Services.AddMarilogWebUI();           // pages, permissions, page services

            builder.RootComponents.Add<App>("#app");
            builder.RootComponents.Add<HeadOutlet>("head::after");
            builder.Services.Configure<UrlsOptions>(builder.Configuration.GetSection("Urls"));
            await builder.Build().RunAsync();
        }
    }
}