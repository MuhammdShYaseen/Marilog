using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Reports.InboxEntryReport;
using Marilog.Contracts.DTOs.Requests.InboxEntryDTOs;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Infrastructure.Helpers.UserIdentity;
using Marilog.Kernel.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    [ApiController]
    [Route("api/inbox-entries")]
    [RequireAnyPermission(PermissionAction.Create, PermissionAction.Update)]
    public class InboxEntriesController : ControllerBase
    {
        private readonly IInboxService _inbox;

        public InboxEntriesController(IInboxService inbox) => _inbox = inbox;

        [HttpPost]
        public async Task<ActionResult<ApiResponse<string>>> Create(CreateInboxEntryRequest request, CancellationToken ct)
            => Ok(ApiResponse<string>.Ok(await _inbox.CreateAsync(request.Direction, request.ReceivedDate, request.Source,
                request.VesselIds ?? [], request.Description, request.StartSequence, ct)));

        [HttpPost("range")]
        public async Task<ActionResult<ApiResponse<List<string>>>> CreateRange(List<CreateInboxEntryItem> items,
             [FromQuery] bool keepInputOrder, CancellationToken ct)
                => Ok(ApiResponse<List<string>>.Ok(await _inbox.CreateRangeAsync(items, keepInputOrder, ct)));

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, UpdateInboxEntryRequest request, CancellationToken ct)
        {
            await _inbox.UpdateAsync(id, request.ReceivedDate, request.Source,
                request.VesselIds ?? [], request.Description, ct);
            return NoContent();
        }

        [HttpPost("{id:int}/links")]
        public async Task<IActionResult> Link(int id, LinkInboxEntryRequest request, CancellationToken ct)
        {
            await _inbox.LinkAsync(id, request.EntityType, request.EntityId, ct);
            return NoContent();
        }

        [HttpDelete("links/{linkId:int}")]
        public async Task<IActionResult> Unlink(int linkId, CancellationToken ct)
        {
            await _inbox.UnlinkAsync(linkId, ct);
            return NoContent();
        }

        [HttpPost("{id:int}/processed")]
        public async Task<IActionResult> MarkProcessed(int id, CancellationToken ct)
        {
            await _inbox.MarkProcessedAsync(id, ct);
            return NoContent();
        }

        [HttpPost("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id, CancellationToken ct)
        {
            await _inbox.CancelAsync(id, ct);
            return NoContent();
        }
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            await _inbox.DeleteAsync(id, ct);
            return NoContent();
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<PagedResponse<InboxEntryResponse>>>> GetPaged([FromQuery] PagedRequest request, CancellationToken ct)
            => Ok(ApiResponse<PagedResponse<InboxEntryResponse>>.Ok(await _inbox.GetPagedAsync(request, ct)));

        [HttpGet("filter")]
        public async Task<ActionResult<ApiResponse<PagedResponse<InboxEntryResponse>>>> GetFiltered([FromQuery] InboxEntryFilter filter, CancellationToken ct)
            => Ok(ApiResponse<PagedResponse<InboxEntryResponse>>.Ok(await _inbox.GetFilteredAsync(filter, ct)));


        [HttpGet("{id:int}")]
        public async Task<ActionResult<ApiResponse<InboxEntryResponse>>> GetbyId(int id, CancellationToken ct)
            => await _inbox.GetByIdAsync(id, ct) is { } entry ? Ok(ApiResponse<InboxEntryResponse>.Ok(entry)) : NotFound();

        [HttpGet("link-candidates")]
        public async Task<ActionResult<ApiResponse<List<LinkCandidateResponse>>>> SearchLinkCandidates([FromQuery] EntityType type, [FromQuery] string? search, CancellationToken ct)
            => Ok(ApiResponse<List<LinkCandidateResponse>>.Ok(await _inbox.SearchLinkCandidatesAsync(type, search, ct)));


    }
}