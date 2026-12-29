using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Requests.ShareholdingDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Infrastructure.Helpers.UserIdentity;
using Marilog.Kernel.Enumerations;
using Marilog.Kernel.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    // Permissions: EntityType.Shareholding. Reading by convention; one save can add, change and
    // delete rows together (the total must stay 100%), so writing needs all three.
    [ApiController]
    [Route("api/shareholdings")]
    public class ShareholdingsController : ControllerBase
    {
        private readonly IShareholdingService _service;

        public ShareholdingsController(IShareholdingService service) => _service = service;

        // onDate: only the holders on that date. Without it, every row (history included).
        [HttpGet("by-company/{companyId:int}")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<ShareholdingResponse>>>> GetByCompany(
            int companyId, [FromQuery] DateOnly? onDate, CancellationToken ct)
            => Ok(ApiResponse<IReadOnlyList<ShareholdingResponse>>.Ok(await _service.GetByCompanyAsync(companyId, onDate, ct)));

        [HttpGet("by-holder/{holderId:int}")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<ShareholdingResponse>>>> GetByHolder(int holderId, CancellationToken ct)
            => Ok(ApiResponse<IReadOnlyList<ShareholdingResponse>>.Ok(await _service.GetByHolderAsync(holderId, ct)));

        [HttpPut("by-company/{companyId:int}")]
        [RequirePermission(EntityType.Shareholding, PermissionCatalog.WriteActions)]
        public async Task<IActionResult> Save(int companyId, [FromBody] SaveShareholdingsRequest request, CancellationToken ct)
        {
            await _service.SaveAsync(companyId, request, ct);
            return NoContent();
        }

        [HttpPost("by-company/{companyId:int}/transfer")]
        [RequirePermission(EntityType.Shareholding, PermissionCatalog.WriteActions)]
        public async Task<IActionResult> Transfer(int companyId, [FromBody] TransferSharesRequest request, CancellationToken ct)
        {
            await _service.TransferAsync(companyId, request, ct);
            return NoContent();
        }
    }
}
