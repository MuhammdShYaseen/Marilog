using Marilog.Kernel.Licensing;
using Marilog.LicenseServer.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Marilog.LicenseServer.Controllers
{
    /// <summary>
    /// Turns a LicenseApiException into { "error": "..." } with its status code,
    /// so the controller actions need no try-catch.
    /// </summary>
    public sealed class LicenseApiErrorAttribute : ExceptionFilterAttribute
    {
        public override void OnException(ExceptionContext context)
        {
            if (context.Exception is not LicenseApiException ex) return;

            context.Result = new ObjectResult(new LicenseApiError(ex.Message)) { StatusCode = ex.StatusCode };
            context.ExceptionHandled = true;
        }
    }
}