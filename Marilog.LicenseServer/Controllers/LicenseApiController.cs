using Marilog.Kernel.Licensing;
using Marilog.LicenseServer.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Org.BouncyCastle.Crmf;

namespace Marilog.LicenseServer.Controllers
{
    /// <summary>
    /// The API Marilog (office) calls. Every call except activation carries the company key
    /// in the X-Company-Key header. Refusals come back as { "error": "..." } with the right status.
    /// </summary>
    [ApiController]
    [LicenseApiError]
    [EnableRateLimiting(RateLimits.Api)]
    public class LicenseApiController(ClientApiService service) : ControllerBase
    {
        [HttpPost(LicenseApi.ActivateRoute)]
        [EnableRateLimiting(RateLimits.Activate)]
        public async Task<ActionResult<ActivateResponse>> Activate(ActivateRequest request,
            [FromHeader(Name = LicenseApi.AppVersionHeader)] string? appVersion, CancellationToken ct) =>
            Ok(await service.ActivateAsync(request, appVersion, ClientIp, ct));

        [HttpGet(LicenseApi.LicenseRoute)]
        public async Task<ActionResult<ActivateResponse>> GetLicense(
            [FromHeader(Name = LicenseApi.CompanyKeyHeader)] string? companyKey,
            [FromHeader(Name = LicenseApi.AppVersionHeader)] string? appVersion, CancellationToken ct) =>
            Ok(await service.GetLicenseAsync(companyKey, appVersion, ct));

        [HttpGet(LicenseApi.ShipsRoute)]
        public async Task<ActionResult<IReadOnlyList<ShipLicenseItem>>> GetShips(
            [FromHeader(Name = LicenseApi.CompanyKeyHeader)] string? companyKey, CancellationToken ct) =>
            Ok(await service.GetShipsAsync(companyKey, ct));

        [HttpPost(LicenseApi.ShipsRoute)]
        public async Task<ActionResult<LicenseResponse>> IssueShip(IssueShipLicenseRequest request,
            [FromHeader(Name = LicenseApi.CompanyKeyHeader)] string? companyKey, CancellationToken ct) =>
            Ok(await service.IssueShipAsync(companyKey, request, ClientIp, ct));



        [HttpPost(LicenseApi.CertificateRoute)]
        public async Task<ActionResult<Kernel.Licensing.CertificateResponse>> GetCertificate(CertificateRequest request,
            [FromHeader(Name = LicenseApi.CompanyKeyHeader)] string? companyKey, CancellationToken ct) =>
            Ok(await service.GetCertificateAsync(companyKey, request, ct));
        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();
    }
}