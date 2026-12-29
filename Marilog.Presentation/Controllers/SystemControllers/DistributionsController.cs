using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Requests.DistributionDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    // Permissions: EntityType.Distribution by convention (approve and cancel = Update).
    [ApiController]
    [Route("api/distributions")]
    public class DistributionsController : ControllerBase
    {
        private readonly IDistributionService _service;

        public DistributionsController(IDistributionService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<DistributionResponse>>>> GetAll(CancellationToken ct)
            => Ok(ApiResponse<IReadOnlyList<DistributionResponse>>.Ok(await _service.GetAllAsync(ct)));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ApiResponse<DistributionResponse>>> GetById(int id, CancellationToken ct)
            => Ok(ApiResponse<DistributionResponse>.Ok(await _service.GetByIdAsync(id, ct)
                ?? throw new KeyNotFoundException($"Distribution {id} not found.")));

        // What a period would give; saves nothing.
        [HttpGet("preview")]
        public async Task<ActionResult<ApiResponse<DistributionPreviewResponse>>> Preview([FromQuery] int companyId,
            [FromQuery] DateOnly periodFrom, [FromQuery] DateOnly periodTo, [FromQuery] DateOnly recordDate,
            [FromQuery] int currencyId, CancellationToken ct)
            => Ok(ApiResponse<DistributionPreviewResponse>.Ok(
                await _service.PreviewAsync(companyId, periodFrom, periodTo, recordDate, currencyId, ct)));

        // Saves a draft and returns its id.
        [HttpPost]
        public async Task<ActionResult<ApiResponse<int>>> Create([FromBody] DistributionRequest request, CancellationToken ct)
            => Ok(ApiResponse<int>.Ok(await _service.CreateAsync(request, ct)));

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] DistributionRequest request, CancellationToken ct)
        {
            await _service.UpdateAsync(id, request, ct);
            return NoContent();
        }

        [HttpPost("{id:int}/approve")]
        public async Task<IActionResult> Approve(int id, CancellationToken ct)
        {
            await _service.ApproveAsync(id, ct);
            return NoContent();
        }

        [HttpPost("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id, CancellationToken ct)
        {
            await _service.CancelAsync(id, ct);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            await _service.DeleteAsync(id, ct);
            return NoContent();
        }
    }
}
