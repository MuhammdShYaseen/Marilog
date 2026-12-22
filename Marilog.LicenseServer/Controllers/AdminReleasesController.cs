using Marilog.LicenseServer.Data;
using Marilog.LicenseServer.Interfaces;
using Marilog.LicenseServer.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.LicenseServer.Controllers
{
    /// <summary>
    /// Upload of a release from the Releases page. A plain form post rather than the live page:
    /// installers are large, and a normal upload handles them best.
    /// </summary>
    [Route("admin/releases")]
    [Authorize]
    public class AdminReleasesController : ControllerBase
    {
        private readonly IReleaseService _releases;
        private readonly IAntiforgery _antiforgery;

        public AdminReleasesController(IReleaseService releases, IAntiforgery antiforgery)
        {
            _releases = releases;
            _antiforgery = antiforgery;
        }

        [HttpPost]
        [BackOnError("/releases")]
        [RequestSizeLimit(ReleaseService.MaxUploadBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = ReleaseService.MaxUploadBytes)]
        public async Task<IActionResult> Publish(
            [FromForm] ReleaseProduct product, [FromForm] string? version, [FromForm] string? notes,
            [FromForm] List<IFormFile> files, CancellationToken ct)
        {
            if (!await _antiforgery.IsRequestValidAsync(HttpContext)) return BadRequest();

            var release = await _releases.PublishAsync(product, version, notes, files, User.Identity?.Name ?? "?", ct);
            return LocalRedirect($"/releases?published={Uri.EscapeDataString($"{ReleaseService.Title(product)} {release.Version}")}");
        }
    }
}
