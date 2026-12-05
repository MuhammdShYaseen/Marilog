using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.LicenseDTOs;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    // No EntityType for "License" → PermissionConvention makes activate/refresh super admin only.
    // The status is open to every signed-in user: the banner shows it to everyone.
    [ApiController]
    [Route("api/license")]
    public class LicenseController : ControllerBase
    {
        private readonly ILicenseService _service;

        public LicenseController(ILicenseService service) => _service = service;

        [Authorize]
        [HttpGet("status")]
        public async Task<ActionResult<ApiResponse<LicenseStatusResponse>>> GetStatus(CancellationToken ct)
            => Ok(ApiResponse<LicenseStatusResponse>.Ok(data: await _service.GetStatusAsync(ct)));

        [HttpPost("activate")]
        public async Task<ActionResult<ApiResponse<LicenseStatusResponse>>> Activate(
            [FromBody] ActivateLicenseRequest request, CancellationToken ct)
            => Ok(ApiResponse<LicenseStatusResponse>.Ok(data: await _service.ActivateAsync(request, ct)));

        [HttpPost("refresh")]
        public async Task<ActionResult<ApiResponse<LicenseStatusResponse>>> Refresh(CancellationToken ct)
            => Ok(ApiResponse<LicenseStatusResponse>.Ok(data: await _service.RefreshAsync(ct)));
    }
}