// ═══════════════════════════════════════════════════════════════════════════════
// Controller
// ═══════════════════════════════════════════════════════════════════════════════

using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Requests.BillOfLadingDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BillOfLadingController : ControllerBase
    {
        private readonly IBillOfLadingService _service;

        public BillOfLadingController(IBillOfLadingService service)
        {
            _service = service;
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ApiResponse<BillOfLadingResponse>>> GetById(int id, CancellationToken ct)
            => Ok(ApiResponse<BillOfLadingResponse>.Ok(await _service.GetByIdAsync(id, ct)));

        [HttpGet("voyage/{voyageId:int}")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<BillOfLadingResponse>>>> GetByVoyage(int voyageId, CancellationToken ct)
        {
            return Ok(ApiResponse<IReadOnlyList<BillOfLadingResponse>>.Ok(await _service.GetByVoyageAsync(voyageId, ct)));
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponse<BillOfLadingResponse>>> Create([FromBody] CreateBillOfLadingRequest request, CancellationToken ct)
            => Ok(ApiResponse<BillOfLadingResponse>.Ok(await _service.CreateAsync(request, ct)));

        [HttpPut("{id:int}")]
        public async Task<ActionResult<ApiResponse<BillOfLadingResponse>>> Update(int id, [FromBody] UpdateBillOfLadingRequest request, CancellationToken ct)
            => Ok(ApiResponse<BillOfLadingResponse>.Ok(await _service.UpdateAsync(id, request, ct)));

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            await _service.DeleteAsync(id, ct);
            return NoContent();
        }

        // ── Sensitive Operations ─────────────────────────────────────────────
        [HttpPatch("{id:int}/bl-number")]
        public async Task<ActionResult<ApiResponse<BillOfLadingResponse>>> ChangeBlNumber(int id, [FromBody] ChangeBlNumberRequest request, CancellationToken ct)
            => Ok(ApiResponse<BillOfLadingResponse>.Ok(await _service.ChangeBlNumberAsync(id, request, ct)));

        [HttpPatch("{id:int}/issuance-type")]
        public async Task<ActionResult<ApiResponse<BillOfLadingResponse>>> ChangeIssuanceType(int id, [FromBody] ChangeIssuanceTypeRequest request, CancellationToken ct)
            => Ok(ApiResponse<BillOfLadingResponse>.Ok(await _service.ChangeIssuanceTypeAsync(id, request, ct)));

        [HttpPatch("{id:int}/link-master-bl")]
        public async Task<ActionResult<ApiResponse<BillOfLadingResponse>>> LinkToMasterBl(int id, [FromBody] LinkToMasterBlRequest request, CancellationToken ct)
            => Ok(ApiResponse<BillOfLadingResponse>.Ok(await _service.LinkToMasterBlAsync(id, request, ct)));
    }
}