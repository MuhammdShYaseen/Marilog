using System.Security.Claims;

namespace Marilog.LicenseServer.Controllers
{
    /// <summary>
    /// Portal customers sign in with their own cookie, apart from the control panel's cookie:
    /// a customer can never reach the panel, and the panel never sees a customer.
    /// </summary>
    public static class CustomerAuth
    {
        public const string Scheme = "Customer";

        public static int? CustomerId(ClaimsPrincipal user) =>
            int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    }
}