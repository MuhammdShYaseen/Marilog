using Marilog.Kernel.Licensing;
using Marilog.LicenseServer.Services;

namespace Marilog.LicenseServer.Endpoints
{
    /// <summary>The API Marilog (office) calls. Errors come back as { "error": "..." } with the right status.</summary>
    public static class ClientApiEndpoints
    {
        public static void MapClientApi(this WebApplication app)
        {
            app.MapPost("/" + LicenseApi.ActivateRoute,
                    (ActivateRequest request, HttpContext http, ClientApiService service, CancellationToken ct) =>
                        Run(() => service.ActivateAsync(request, Version(http), Ip(http), ct)))
                .RequireRateLimiting(RateLimits.Activate);

            app.MapGet("/" + LicenseApi.LicenseRoute,
                    (HttpContext http, ClientApiService service, CancellationToken ct) =>
                        Run(() => service.GetLicenseAsync(Key(http), Version(http), ct)))
                .RequireRateLimiting(RateLimits.Api);

            app.MapGet("/" + LicenseApi.ShipsRoute,
                    (HttpContext http, ClientApiService service, CancellationToken ct) =>
                        Run(() => service.GetShipsAsync(Key(http), ct)))
                .RequireRateLimiting(RateLimits.Api);

            app.MapPost("/" + LicenseApi.ShipsRoute,
                    (IssueShipLicenseRequest request, HttpContext http, ClientApiService service, CancellationToken ct) =>
                        Run(() => service.IssueShipAsync(Key(http), request, Ip(http), ct)))
                .RequireRateLimiting(RateLimits.Api);
        }

        private static async Task<IResult> Run<T>(Func<Task<T>> action)
        {
            try
            {
                return Results.Ok(await action());
            }
            catch (LicenseApiException ex)
            {
                return Results.Json(new LicenseApiError(ex.Message), statusCode: ex.StatusCode);
            }
        }

        private static string? Key(HttpContext http) => http.Request.Headers[LicenseApi.CompanyKeyHeader].FirstOrDefault();
        private static string? Version(HttpContext http) => http.Request.Headers[LicenseApi.AppVersionHeader].FirstOrDefault();
        internal static string? Ip(HttpContext http) => http.Connection.RemoteIpAddress?.ToString();
    }
}