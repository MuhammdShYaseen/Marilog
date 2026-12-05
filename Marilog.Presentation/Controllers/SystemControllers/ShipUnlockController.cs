using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.LicenseDTOs;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    // No EntityType for "ShipUnlock" → PermissionConvention makes every action super admin only.
    [ApiController]
    [Route("api/ship-unlock")]
    public class ShipUnlockController : ControllerBase
    {
        private readonly IShipUnlockService _service;

        public ShipUnlockController(IShipUnlockService service) => _service = service;

        [HttpPost("license/{vesselId:int}")]
        public async Task<ActionResult<ApiResponse<ShipLicenseFileResponse>>> IssueShipLicense(int vesselId, CancellationToken ct)
            => Ok(ApiResponse<ShipLicenseFileResponse>.Ok(data: await _service.IssueShipLicenseAsync(vesselId, ct)));

        [HttpGet("licenses")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<IssuedShipLicenseResponse>>>> GetShipLicenses(CancellationToken ct)
            => Ok(ApiResponse<IReadOnlyList<IssuedShipLicenseResponse>>.Ok(data: await _service.GetShipLicensesAsync(ct)));

        [HttpGet("code")]
        public async Task<ActionResult<ApiResponse<string>>> GetUnlockCode(
            [FromQuery] string imo, [FromQuery] string request, CancellationToken ct)
            => Ok(ApiResponse<string>.Ok(data: await _service.GetUnlockCodeAsync(imo, request, ct)));
    }
}