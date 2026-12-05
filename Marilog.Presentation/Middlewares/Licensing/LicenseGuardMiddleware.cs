using System.Text.Json;
using Marilog.Application.Services.ApplicationServices.Licensing;
using Marilog.Contracts.Common;

namespace Marilog.Presentation.Middlewares.Licensing
{
    /// <summary>
    /// Makes Marilog read only when the license does not allow changes
    /// (not activated, expired after the grace days, clock turned back).
    /// Reading, signing in and out, the License page and backup/restore always work.
    /// </summary>
    public class LicenseGuardMiddleware
    {
        private static readonly string[] AlwaysAllowed = ["/api/auth", "/api/license", "/api/backup"];

        private readonly RequestDelegate _next;
        private readonly LicenseGate _gate;

        public LicenseGuardMiddleware(RequestDelegate next, LicenseGate gate)
        {
            _next = next;
            _gate = gate;
        }

        public async Task Invoke(HttpContext context)
        {
            var request = context.Request;
            var isReading = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)
                            || HttpMethods.IsOptions(request.Method);

            if (isReading || AlwaysAllowed.Any(path => request.Path.StartsWithSegments(path)))
            {
                await _next(context);
                return;
            }

            var check = _gate.Check(DateTime.UtcNow);
            if (check.CanWrite)
            {
                await _next(context);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new ApiErrorResponse
            {
                Success = false,
                Message = check.Message ?? "Marilog is read only.",
                ErrorCode = "LicenseReadOnly"
            }));
        }
    }
}