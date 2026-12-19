using Microsoft.Extensions.FileProviders;

namespace Marilog.Presentation
{
    /// <summary>
    /// Serves the published Marilog.Web.Client pages from the API's own address (Personal and Server).
    /// In Visual Studio the client runs on its own address, so Program.cs doesn't use this.
    /// </summary>
    public static class WebClientHosting
    {
        public static void Serve(WebApplication app, string webClientFolder)
        {
            var files = new PhysicalFileProvider(webClientFolder);

            // Tells Marilog.Web.Client that the API is on this same address (its Program.cs).
            app.Use(async (context, next) =>
            {
                if (context.Request.Path.Equals("/appsettings.json", StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsync("{\"ApiSettings\":{\"SameOrigin\":\"true\"}}");
                    return;
                }
                await next();
            });

            // No file comes from the cache unchecked: after an update the same names hold new content.
            var staticFiles = new StaticFileOptions
            {
                FileProvider = files,
                ServeUnknownFileTypes = true,
                // Every file is checked again on each load (a 304 when unchanged).
                // Otherwise browsers and WebView2 keep old copies of marilog.js, app.css... after an update.
                OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache"
            };

            app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
            app.UseStaticFiles(staticFiles);

            // Page addresses (/vessels, /documents/12...) load index.html; the pages handle sign-in themselves.
            app.MapFallbackToFile("index.html", staticFiles).AllowAnonymous();
        }
    }
}