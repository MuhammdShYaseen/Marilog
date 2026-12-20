using Marilog.Contracts.Common;
using Marilog.Presentation.Middlewares.ErrorHandler;
using Marilog.Presentation.Middlewares.Licensing;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Extensions
{
    public static class MiddlewareExtensions
    {
        public static IServiceCollection AddModelStateValidationHandler (this IServiceCollection services)
        {
            services.Configure<ApiBehaviorOptions>(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var errors = context.ModelState
                        .Where(x => x.Value?.Errors != null && x.Value.Errors.Count > 0)
                        .SelectMany(x => x.Value!.Errors.Select(e =>
                                     string.IsNullOrWhiteSpace(x.Key) ? e.ErrorMessage : $"{x.Key}: {e.ErrorMessage}"))
                        .ToList();

                    return new BadRequestObjectResult(new ApiErrorResponse
                    {
                        Success = false,
                        Message = "Validation error",
                        Errors = errors,
                        ErrorCode = "BadRequest"
                    });
                };
            });
            return services;
        }
        public static IApplicationBuilder UseErrorHandler(this IApplicationBuilder app)
        {
            return app.UseMiddleware<ErrorHandlerMiddleware>();
        }
        public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app)
        {
            return app.UseMiddleware<CorrelationIdMiddleware>();
        }
        public static IApplicationBuilder UseRequestResponseLogging(this IApplicationBuilder app)
        {
            return app.UseMiddleware<RequestResponseLoggingMiddleware>();
        }
        public static IApplicationBuilder UseLicenseGuard(this IApplicationBuilder app)
        {
            return app.UseMiddleware<LicenseGuardMiddleware>();
        }

    }
}
