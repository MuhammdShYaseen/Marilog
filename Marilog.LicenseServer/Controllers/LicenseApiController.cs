using Marilog.Kernel.Licensing;
using Marilog.LicenseServer.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Marilog.LicenseServer.Controllers
{
    /// <summary>
    /// The API Marilog (office) calls. Every call except activation carries the company key
    /// in the X-Company-Key header. Refusals come back as { "error": "..." } with the right status.
    /// </summary>
    [ApiController]
    [LicenseApiError]
    [EnableRateLimiting(RateLimits.Api)]
    public class LicenseApiController : ControllerBase
    {
        private readonly IClientApiService _service;

        public LicenseApiController(IClientApiService service) => _service = service;

        [HttpPost(LicenseApi.ActivateRoute)]
        [EnableRateLimiting(RateLimits.Activate)]
        public async Task<ActionResult<ActivateResponse>> Activate(ActivateRequest request,
            [FromHeader(Name = LicenseApi.AppVersionHeader)] string? appVersion, CancellationToken ct) =>
            Ok(await _service.ActivateAsync(request, appVersion, ClientIp, ct));

        [HttpGet(LicenseApi.LicenseRoute)]
        public async Task<ActionResult<ActivateResponse>> GetLicense(
            [FromHeader(Name = LicenseApi.CompanyKeyHeader)] string? companyKey,
            [FromHeader(Name = LicenseApi.AppVersionHeader)] string? appVersion, CancellationToken ct) =>
            Ok(await _service.GetLicenseAsync(companyKey, appVersion, ct));

        [HttpGet(LicenseApi.ShipsRoute)]
        public async Task<ActionResult<IReadOnlyList<ShipLicenseItem>>> GetShips(
            [FromHeader(Name = LicenseApi.CompanyKeyHeader)] string? companyKey, CancellationToken ct) =>
            Ok(await _service.GetShipsAsync(companyKey, ct));

        [HttpPost(LicenseApi.ShipsRoute)]
        public async Task<ActionResult<LicenseResponse>> IssueShip(IssueShipLicenseRequest request,
            [FromHeader(Name = LicenseApi.CompanyKeyHeader)] string? companyKey, CancellationToken ct) =>
            Ok(await _service.IssueShipAsync(companyKey, request, ClientIp, ct));

        [HttpPost(LicenseApi.CertificateRoute)]
        public async Task<ActionResult<CertificateResponse>> GetCertificate(CertificateRequest request,
            [FromHeader(Name = LicenseApi.CompanyKeyHeader)] string? companyKey, CancellationToken ct) =>
            Ok(await _service.GetCertificateAsync(companyKey, request, ct));

        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();
    }
}