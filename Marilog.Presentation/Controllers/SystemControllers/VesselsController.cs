using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Requests.Common;
using Marilog.Contracts.DTOs.Requests.VesselDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VesselsController : ControllerBase
    {
        private readonly IVesselService _service;

        public VesselsController(IVesselService service)
        {
            _service = service;
        }

        // ── Queries ──────────────────────────────────────────────

        [HttpGet("{id:int}")]
        public async Task<ActionResult<VesselResponse>> GetById(int id, CancellationToken ct)
        {
            var result = await _service.GetByIdAsync(id, ct);
            return result is null ? NotFound() : Ok(ApiResponse<VesselResponse>.Ok(result));
        }

        [HttpGet("by-imo/{imoNumber}")]
        public async Task<ActionResult<VesselResponse>> GetByImo(string imoNumber, CancellationToken ct)
        {
            var result = await _service.GetByImoAsync(imoNumber, ct);
            return result is null ? NotFound() : Ok(ApiResponse<VesselResponse>.Ok(result));
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<VesselResponse>>> GetAll(CancellationToken ct)
        {
            var result = await _service.GetAllAsync(ct);
            return Ok(ApiResponse<IReadOnlyList<VesselResponse>>.Ok(result));
        }

        [HttpGet("lookup")]
        public async Task<ActionResult<IReadOnlyList<VesselLookupResponse>>> GetAsLookUpAll(CancellationToken ct)
        {
            var result = await _service.GetAllAsLookUpAsync(ct);
            return Ok(ApiResponse<IReadOnlyList<VesselLookupResponse>>.Ok(result));
        }

        [HttpGet("active")]
        public async Task<ActionResult<IReadOnlyList<VesselResponse>>> GetActive(CancellationToken ct)
        {
            var result = await _service.GetActiveAsync(ct);
            return Ok(ApiResponse< IReadOnlyList<VesselResponse>>.Ok(result));
        }

        [HttpGet("by-company/{companyId:int}")]
        public async Task<ActionResult<IReadOnlyList<VesselResponse>>> GetByCompany(int companyId, CancellationToken ct)
        {
            var result = await _service.GetByCompanyAsync(companyId, ct);
            return Ok(ApiResponse<IReadOnlyList<VesselResponse>>.Ok(result));
        }

        // ── Commands ────────────────────────────────────────────

        [HttpPost]
        public async Task<ActionResult<VesselResponse>> Create(CreateVesselRequest request, CancellationToken ct)
        {
            var result = await _service.CreateAsync(
                request.CompanyId,
                request.VesselName,
                request.ImoNumber,
                request.GrossTonnage,
                request.FlagCountryId,
                request.Notes,
                request.VesselTypeId,
                ct
            );

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, ApiResponse<VesselResponse>.Ok(result));
        }
        [HttpPost("batch")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<VesselResponse>>>> CreateRange(
        [FromBody] IEnumerable<CreateVesselRequest> requests,
        CancellationToken ct)
        {
            var commands = requests.Select(r => new CreateVesselRequest(
                r.CompanyId,
                r.VesselName,
                r.ImoNumber,
                r.GrossTonnage,
                r.FlagCountryId,
                r.Notes,
                r.VesselTypeId
            ));

            var result = await _service.CreateRangeAsync(commands, ct);
            return Ok(ApiResponse<IReadOnlyList<VesselResponse>>.Ok(result));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, UpdateVesselRequest request, CancellationToken ct)
        {
            await _service.UpdateAsync(
                id,
                request.VesselName,
                request.ImoNumber,
                request.GrossTonnage,
                request.FlagCountryId,
                request.Notes,
                request.VesselTypeId,
                request.CompanyId,
                ct
            );

            return NoContent();
        }

        [HttpPost("{id:int}/activate")]
        public async Task<IActionResult> Activate(int id, CancellationToken ct)
        {
            await _service.ActivateAsync(id, ct);
            return NoContent();
        }

        [HttpPost("{id:int}/deactivate")]
        public async Task<IActionResult> Deactivate(int id, CancellationToken ct)
        {
            await _service.DeactivateAsync(id, ct);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            await _service.DeleteAsync(id, ct);
            return NoContent();
        }


        // ── Certificates ─────────────────────────────────────────────────────────────

        [HttpPost("{id}/certificates")]
        public async Task<IActionResult> AddCertificate(int id,
            [FromBody] UpsertCertificateRequest request, CancellationToken ct)
        {
            await _service.AddCertificateAsync(id, request, ct);
            return NoContent();
        }
        [HttpPost("{id}/certificates/range")]
        public async Task<IActionResult> AddRangeCertificates(int id, [FromBody] IEnumerable<UpsertCertificateRequest> requests, CancellationToken ct)
        {
            await _service.AddRangCertificateAsync(id, requests, ct);
            return NoContent();
        }
        [HttpPut("{id}/certificates/{index}")]
        public async Task<IActionResult> UpdateCertificate(int id, int index,
            [FromBody] UpsertCertificateRequest request, CancellationToken ct)
        {
            await _service.UpdateCertificateAsync(id, index, request, ct);
            return NoContent();
        }

        [HttpDelete("{id}/certificates/{index}")]
        public async Task<IActionResult> RemoveCertificate(int id, int index, CancellationToken ct)
        {
            await _service.RemoveCertificateAsync(id, index, ct);
            return NoContent();
        }
    }
}
