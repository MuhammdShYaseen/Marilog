using System.Threading.RateLimiting;

namespace Marilog.LicenseServer.Controllers
{
    /// <summary>Per-IP limits: guessing activation codes or passwords becomes useless.</summary>
    public static class RateLimits
    {
        public const string Activate = "activate";
        public const string SignIn = "signin";
        public const string Api = "api";

        public static void AddLicenseRateLimits(this IServiceCollection services) =>
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy(Activate, http => PerIp(http, 5));
                options.AddPolicy(SignIn, http => PerIp(http, 10));
                options.AddPolicy(Api, http => PerIp(http, 60));
            });

        private static RateLimitPartition<string> PerIp(HttpContext http, int perMinute) =>
            RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = perMinute, Window = TimeSpan.FromMinutes(1) });
    }
}