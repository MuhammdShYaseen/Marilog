using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Requests.CrewDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    [ApiController]
    [Route("api/crew-contracts")]
    public class CrewContractsController : ControllerBase
    {
        private readonly ICrewContractService _service;

        public CrewContractsController(ICrewContractService service)
        {
            _service = service;
        }

        // ─────────────────────────────────────────────
        // Queries
        // ─────────────────────────────────────────────

        [HttpGet("{id:int}")]
        public async Task<ActionResult<CrewContractResponse>> GetById(int id, CancellationToken ct)
        {
            var contract = await _service.GetByIdAsync(id, ct);
            return contract is null ? NotFound() : Ok(ApiResponse<CrewContractResponse>.Ok(contract));
        }

        [HttpGet("by-person/{personId:int}")]
        public async Task<ActionResult<IReadOnlyList<CrewContractResponse>>> GetByPerson(int personId, CancellationToken ct)
        {
            var contracts = await _service.GetByPersonAsync(personId, ct);
            return Ok(ApiResponse<IReadOnlyList<CrewContractResponse>>.Ok(contracts));
        }

        [HttpGet("by-vessel/{vesselId:int}")]
        public async Task<ActionResult<IReadOnlyList<CrewContractResponse>>> GetByVessel(int vesselId, CancellationToken ct)
        {
            var contracts = await _service.GetByVesselAsync(vesselId, ct);
            return Ok(ApiResponse<IReadOnlyList<CrewContractResponse>>.Ok(contracts));
        }

        [HttpGet("active/by-vessel/{vesselId:int}")]
        public async Task<ActionResult<IReadOnlyList<CrewContractResponse>>> GetActiveByVessel(int vesselId, CancellationToken ct)
        {
            var contracts = await _service.GetActiveByVesselAsync(vesselId, ct);
            return Ok(ApiResponse<IReadOnlyList<CrewContractResponse>>.Ok(contracts));
        }

        [HttpGet("active-master/{vesselId:int}")]
        public async Task<ActionResult<CrewContractResponse>> GetActiveMaster(int vesselId, CancellationToken ct)
        {
            var contract = await _service.GetActiveMasterAsync(vesselId, ct);
            return contract is null ? NotFound() : Ok(ApiResponse<CrewContractResponse>.Ok(contract));
        }

        [HttpGet("active-on-date")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<CrewContractResponse>>>> GetActiveOnDate(
            [FromQuery] DateOnly date,
            CancellationToken ct)
        {
            var contracts = await _service.GetActiveOnDateAsync(date, ct);
            return Ok(ApiResponse<IReadOnlyList<CrewContractResponse>>.Ok(contracts));
        }

        [HttpGet("about-expire")]
        public async Task<ActionResult<IReadOnlyList<CrewContractResponse>>> GetAboutExpire(CancellationToken ct)
        {
            var contracts = await _service.GetAboutExpireAsync(ct);
            return Ok(ApiResponse<IReadOnlyList<CrewContractResponse>>.Ok(contracts));
        }

        [HttpGet("all")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<CrewContractResponse>>>> GetAll(CancellationToken ct)
        {
            var contracts = await _service.GetAllAsync(ct);

            return Ok(ApiResponse<IReadOnlyList<CrewContractResponse>>.Ok(contracts));
        }

        // ─────────────────────────────────────────────
        // Commands
        // ─────────────────────────────────────────────

        [HttpPost]
        public async Task<ActionResult<CrewContractResponse>> Create(
            [FromBody] CreateCrewContractRequest request,
            CancellationToken ct)
        {
            var contract = await _service.CreateAsync(
                request.DurationInMonth,
                request.PersonId,
                request.VesselId,
                request.RankId,
                request.MonthlyWage,
                request.SignOnDate,
                request.SignOnPort,
                request.Notes,
                ct);

            return CreatedAtAction(nameof(GetById), new { id = contract.ContractId }, ApiResponse<CrewContractResponse>.Ok(contract));
        }

        [HttpPost("batch")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<CrewContractResponse>>>> CreateRange(
        [FromBody] IEnumerable<CreateCrewContractRequest> requests,
        CancellationToken ct)
        {
            var commands = requests.Select(r => new CreateCrewContractRequest
            {
                PersonId =  r.PersonId,
                VesselId = r.VesselId,
                RankId =  r.RankId,
                MonthlyWage =  r.MonthlyWage,
                SignOnDate = r.SignOnDate,
                SignOnPort = r.SignOnPort,
                Notes = r.Notes,
                DurationInMonth = r.DurationInMonth
            });

            var result = await _service.CreateRangeAsync(commands, ct);
            return Ok(ApiResponse<IReadOnlyList<CrewContractResponse>>.Ok(result));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateCrewContractRequest request, CancellationToken ct)
        {
            if (id != request.Id)
                throw new BadHttpRequestException("ContractId incorrect");

            await _service.UpdateAsync
            (
                request.Id,
                request.DurationInMonth,
                request.PersonId,
                request.VesselId, 
                request.RankId,
                request.MonthlyWage,
                request.SignOnDate,
                request.SignOnPort,
                request.Notes,
                ct
            );
            return NoContent();
        }

        [HttpPatch("{id:int}/sign-off")]
        public async Task<IActionResult> SignOff(
            int id,
            [FromBody] SignOffCrewContractRequest request,
            CancellationToken ct)
        {
            await _service.SignOffAsync(id, request.SignOffDate, request.SignOffPort, ct);
            return NoContent();
        }


        [HttpPatch("{id:int}/wages-paid-by")]
        public async Task<IActionResult> SetWagesPaidBy(int id, [FromBody] SetWagesPaidByRequest request, CancellationToken ct)
        {
            await _service.SetWagesPaidByAsync(id, request.WagesPaidBy, ct);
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
