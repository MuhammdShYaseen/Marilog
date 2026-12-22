using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Marilog.LicenseServer.Controllers
{
    /// <summary>
    /// For the form posts: a refusal (InvalidOperationException) goes back to the page with ?error=...,
    /// so the controller actions need no try-catch.
    /// </summary>
    public sealed class BackOnErrorAttribute : ExceptionFilterAttribute
    {
        private readonly string _page;

        public BackOnErrorAttribute(string page) => _page = page;

        /// <summary>Also sends the email typed in the form back to the page.</summary>
        public bool KeepEmail { get; set; }

        public override void OnException(ExceptionContext context)
        {
            if (context.Exception is not InvalidOperationException ex) return;

            var url = $"{_page}?error={Uri.EscapeDataString(ex.Message)}";
            if (KeepEmail && context.HttpContext.Request.HasFormContentType)
                url += $"&email={Uri.EscapeDataString(context.HttpContext.Request.Form["email"].ToString())}";

            context.Result = new LocalRedirectResult(url);
            context.ExceptionHandled = true;
        }
    }
}
