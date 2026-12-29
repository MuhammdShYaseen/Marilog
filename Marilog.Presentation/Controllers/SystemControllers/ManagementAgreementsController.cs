using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Requests.ManagementAgreementDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    // Permissions: EntityType.ManagementAgreement by convention.
    [ApiController]
    [Route("api/management-agreements")]
    public class ManagementAgreementsController : ControllerBase
    {
        private readonly IManagementAgreementService _service;

        public ManagementAgreementsController(IManagementAgreementService service) => _service = service;

        [HttpGet("by-vessel/{vesselId:int}")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<ManagementAgreementResponse>>>> GetByVessel(int vesselId, CancellationToken ct)
            => Ok(ApiResponse<IReadOnlyList<ManagementAgreementResponse>>.Ok(await _service.GetByVesselAsync(vesselId, ct)));

        [HttpPost]
        public async Task<ActionResult<ApiResponse<ManagementAgreementResponse>>> Create([FromBody] ManagementAgreementRequest request, CancellationToken ct)
            => Ok(ApiResponse<ManagementAgreementResponse>.Ok(await _service.CreateAsync(request, ct)));

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] ManagementAgreementRequest request, CancellationToken ct)
        {
            await _service.UpdateAsync(id, request, ct);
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
