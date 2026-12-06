using Marilog.LicenseServer.Data;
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
    public class AdminReleasesController(ReleaseService releases, IAntiforgery antiforgery) : ControllerBase
    {
        [HttpPost]
        [RequestSizeLimit(ReleaseService.MaxUploadBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = ReleaseService.MaxUploadBytes)]
        public async Task<IActionResult> Publish(
            [FromForm] ReleaseProduct product, [FromForm] string? version, [FromForm] string? notes,
            [FromForm] List<IFormFile> files, CancellationToken ct)
        {
            if (!await antiforgery.IsRequestValidAsync(HttpContext)) return BadRequest();

            try
            {
                var release = await releases.PublishAsync(product, version, notes, files, User.Identity?.Name ?? "?", ct);
                return LocalRedirect($"/releases?published={Uri.EscapeDataString($"{ReleaseService.Title(product)} {release.Version}")}");
            }
            catch (InvalidOperationException ex)
            {
                return LocalRedirect($"/releases?error={Uri.EscapeDataString(ex.Message)}");
            }
        }
    }
}