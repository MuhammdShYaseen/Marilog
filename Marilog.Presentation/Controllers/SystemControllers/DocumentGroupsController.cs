using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Requests.DocumentGroupDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    // Permissions: EntityType.DocumentGroup by convention (GET = Read, POST "" = Create,
    // PUT and the document add/remove routes = Update, DELETE {id} = Delete).
    [ApiController]
    [Route("api/document-groups")]
    public class DocumentGroupsController : ControllerBase
    {
        private readonly IDocumentGroupService _service;

        public DocumentGroupsController(IDocumentGroupService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<DocumentGroupResponse>>>> GetAll(CancellationToken ct)
            => Ok(ApiResponse<IReadOnlyList<DocumentGroupResponse>>.Ok(await _service.GetAllAsync(ct)));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ApiResponse<DocumentGroupDetailResponse>>> GetById(int id, CancellationToken ct)
        {
            var group = await _service.GetByIdAsync(id, ct)
                ?? throw new KeyNotFoundException($"Document group {id} not found.");
            return Ok(ApiResponse<DocumentGroupDetailResponse>.Ok(group));
        }

        // The group a document is in — directly, or through its top-level document.
        [HttpGet("by-document/{documentId:int}")]
        public async Task<ActionResult<ApiResponse<DocumentGroupMembershipResponse>>> GetByDocument(int documentId, CancellationToken ct)
            => Ok(ApiResponse<DocumentGroupMembershipResponse>.Ok(await _service.GetByDocumentAsync(documentId, ct)));

        [HttpPost]
        public async Task<ActionResult<ApiResponse<DocumentGroupResponse>>> Create([FromBody] CreateDocumentGroupRequest request, CancellationToken ct)
            => Ok(ApiResponse<DocumentGroupResponse>.Ok(await _service.CreateAsync(request, ct)));

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateDocumentGroupRequest request, CancellationToken ct)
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

        [HttpPost("{id:int}/documents")]
        public async Task<IActionResult> AddDocuments(int id, [FromBody] AddDocumentsToGroupRequest request, CancellationToken ct)
        {
            await _service.AddDocumentsAsync(id, request, ct);
            return NoContent();
        }

        [HttpDelete("{id:int}/documents/{documentId:int}")]
        public async Task<IActionResult> RemoveDocument(int id, int documentId, CancellationToken ct)
        {
            await _service.RemoveDocumentAsync(id, documentId, ct);
            return NoContent();
        }
    }
}