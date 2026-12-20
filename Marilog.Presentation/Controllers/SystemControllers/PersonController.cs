
using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Reports.PersonReports;
using Marilog.Contracts.DTOs.Requests.Common;
using Marilog.Contracts.DTOs.Requests.PersonDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Infrastructure.Helpers.UserIdentity;
using Marilog.Kernel.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PersonController : ControllerBase
    {
        private readonly IPersonService _service;

        public PersonController(IPersonService service)
        {
            _service = service;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<PersonResponse>> GetById(int id, CancellationToken ct)
        {
            var result = await _service.GetByIdAsync(id, ct);
            if (result is null) return NotFound();
            return Ok(ApiResponse<PersonResponse>.Ok(result));
        }

        [HttpGet("passport/{passportNo}")]
        public async Task<ActionResult<PersonResponse>> GetByPassport(string passportNo, CancellationToken ct)
        {
            var result = await _service.GetByPassportAsync(passportNo, ct);
            if (result is null) return NotFound();
            return Ok(ApiResponse<PersonResponse>.Ok(result));
        }

        [HttpGet("seamanbook/{seamanBookNo}")]
        public async Task<ActionResult<PersonResponse>> GetBySeamanBook(string seamanBookNo, CancellationToken ct)
        {
            var result = await _service.GetBySeamanBookAsync(seamanBookNo, ct);
            if (result is null) return NotFound();
            return Ok(ApiResponse<PersonResponse>.Ok(result));
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<PersonResponse>>> GetAll(CancellationToken ct)
            => Ok(ApiResponse<IReadOnlyList<PersonResponse>>.Ok(await _service.GetAllAsync(ct)));

        [HttpGet("active")]
        public async Task<ActionResult<IReadOnlyList<PersonResponse>>> GetActive(CancellationToken ct)
            => Ok(ApiResponse<IReadOnlyList<PersonResponse>>.Ok(await _service.GetActiveAsync(ct)));

        [HttpGet("search")]
        public async Task<ActionResult<IReadOnlyList<PersonResponse>>> Search([FromQuery] string term, CancellationToken ct)
            => Ok(ApiResponse<IReadOnlyList<PersonResponse>>.Ok(await _service.SearchAsync(term, ct)));

        [HttpGet("expiring-passports")]
        public async Task<ActionResult<IReadOnlyList<PersonResponse>>> GetWithExpiringPassports([FromQuery] int withinDays, CancellationToken ct)
            => Ok(ApiResponse<IReadOnlyList<PersonResponse>>.Ok(await _service.GetWithExpiringPassportsAsync(withinDays, ct)));


        [RequirePermission(EntityType.Person, PermissionAction.Read)]
        [HttpPost("filter")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<PersonResponse>>>> GetFiltered([FromBody] PersonFilterOptions filter, CancellationToken ct)
            => Ok(ApiResponse<IReadOnlyList<PersonResponse>>.Ok(await _service.GetFilteredPersonsAsync(filter, ct)));

        [HttpPost]
        public async Task<ActionResult<PersonResponse>> Create([FromBody] CreatePersonRequest request, CancellationToken ct)
        {
            var response = await _service.CreateAsync(
                request.BankName,
                request.IBAN,
                request.IsPassportExpired,
                request.BankSwiftCode,
                request.FullName,
                request.Nationality,
                request.PassportNo,
                request.PassportExpiry,
                request.SeamanBookNo,
                request.DateOfBirth,
                request.Phone,
                request.Email,
                ct
            );
            return CreatedAtAction(nameof(GetById), new { id = response.Id }, ApiResponse<PersonResponse>.Ok(response));
        }

        [HttpPost("batch")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<PersonResponse>>>> CreateRange(
        [FromBody] IEnumerable<CreatePersonRequest> requests,
        CancellationToken ct)
        {
            var commands = requests.Select(r => new CreatePersonRequest
            {
                BankName = r.BankName,
                IBAN = r.IBAN,
                IsPassportExpired = r.IsPassportExpired,
                FullName =r.FullName,
                BankSwiftCode = r.BankSwiftCode,
                Nationality = r.Nationality,
                PassportNo = r.PassportNo,
                PassportExpiry = r.PassportExpiry,
                SeamanBookNo = r.SeamanBookNo,
                DateOfBirth = r.DateOfBirth,
                Phone = r.Phone,
                Email = r.Email
            });

            var result = await _service.CreateRangeAsync(commands, ct);
            return Ok(ApiResponse<IReadOnlyList<PersonResponse>>.Ok(result));
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdatePersonRequest request, CancellationToken ct)
        {
            await _service.UpdateAsync(
                id,
                request.FullName,
                request.Nationality,
                request.PassportNo,
                request.PassportExpiry,
                request.SeamanBookNo,
                request.DateOfBirth,
                request.Phone,
                request.Email,
                ct
            );
            return NoContent();
        }

        [HttpPut("{id:int}/suitability-rating")]
        public async Task<IActionResult> UpdateSuitabilityRating(int id, UpdateSuitabilityRatingRequest request, CancellationToken ct)
        {
            await _service.UpdateSuitabilityRatingAsync(id, request, ct);
            return NoContent();
        }

        [HttpPatch("{id}/activate")]
        public async Task<IActionResult> Activate(int id, CancellationToken ct)
        {
            await _service.ActivateAsync(id, ct);
            return NoContent();
        }

        [HttpPatch("{id}/deactivate")]
        public async Task<IActionResult> Deactivate(int id, CancellationToken ct)
        {
            await _service.DeactivateAsync(id, ct);
            return NoContent();
        }

        // ── Bank Account Endpoints ───────────────────────────────────────────────

        [HttpPut("{id}/bank-account")]
        public async Task<IActionResult> UpdateBankAccount(int id, [FromBody] UpdateBankAccountRequest request, CancellationToken ct)
        {
            await _service.UpdateBankAccountAsync(id, request.BankName, request.IBAN, request.BankSwiftCode, ct);
            return NoContent();
        }

        [HttpPost("{id}/bank-account/clear")]
        public async Task<IActionResult> ClearBankAccount(int id, CancellationToken ct)
        {
            await _service.ClearBankAccountAsync(id, ct);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            await _service.DeleteAsync(id, ct);
            return NoContent();
        }

        // ── Certificates ─────────────────────────────────────────────────────────────
        [RequirePermission(EntityType.PersonCertificate, PermissionAction.Create)]
        [HttpPost("{id}/certificates")]
        public async Task<IActionResult> AddCertificate(int id,
            [FromBody] UpsertCertificateRequest request, CancellationToken ct)
        {
            await _service.AddCertificateAsync(id, request, ct);
            return NoContent();
        }


        [RequirePermission(EntityType.PersonCertificate, PermissionAction.Create)]
        [HttpPost("{id}/certificates/range")]
        public async Task<IActionResult> AddRangeCertificates(int id,
            [FromBody] IEnumerable<UpsertCertificateRequest> requests, CancellationToken ct)
        {
            await _service.AddRangCertificateAsync(id, requests, ct);
            return NoContent();
        }

        [RequirePermission(EntityType.PersonCertificate, PermissionAction.Update)]
        [HttpPut("{id}/certificates/{index}")]
        public async Task<IActionResult> UpdateCertificate(int id, int index,
            [FromBody] UpsertCertificateRequest request, CancellationToken ct)
        {
            await _service.UpdateCertificateAsync(id, index, request, ct);
            return NoContent();
        }

        [RequirePermission(EntityType.PersonCertificate, PermissionAction.Delete)]
        [HttpDelete("{id}/certificates/{index}")]
        public async Task<IActionResult> RemoveCertificate(int id, int index, CancellationToken ct)
        {
            await _service.RemoveCertificateAsync(id, index, ct);
            return NoContent();
        }

        // ── Sea Services ─────────────────────────────────────────────────────────────

        [HttpPost("{id}/sea-services")]
        public async Task<IActionResult> AddSeaService(int id,
            [FromBody] UpsertSeaServiceRequest request, CancellationToken ct)
        {
            await _service.AddSeaServiceAsync(id, request, ct);
            return NoContent();
        }

        [HttpPut("{id}/sea-services/{index}")]
        public async Task<IActionResult> UpdateSeaService(int id, int index,
            [FromBody] UpsertSeaServiceRequest request, CancellationToken ct)
        {
            await _service.UpdateSeaServiceAsync(id, index, request, ct);
            return NoContent();
        }

        [HttpDelete("{id}/sea-services/{index}")]
        public async Task<IActionResult> RemoveSeaService(int id, int index, CancellationToken ct)
        {
            await _service.RemoveSeaServiceAsync(id, index, ct);
            return NoContent();
        }
    }
}
