using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Reports.DocumentReports;
using Marilog.Contracts.DTOs.Requests.DocumentAdjustmentDTOs;
using Marilog.Contracts.DTOs.Requests.DocumentDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.DocumentExtraction;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Infrastructure.Helpers.UserIdentity;
using Marilog.Kernel.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{



    [ApiController]
    [Route("api/documents")]
    public class DocumentsController : ControllerBase
    {
        private readonly IDocumentService _service;
        private readonly IDocumentExtractionService _extraction;
        public DocumentsController(IDocumentService service, IDocumentExtractionService extraction)
        {
            _service = service;
            _extraction = extraction;
        }

        // ─────────────────────────────────────────────
        // Queries
        // ─────────────────────────────────────────────

        [HttpGet("{id:int}")]
        public async Task<ActionResult<DocumentResponse>> GetById(int id, CancellationToken ct, [FromQuery] bool treeView = false)
        {
            var doc = await _service.GetByIdAsync(id, treeView, ct);
            return doc is null ? NotFound() : Ok(ApiResponse<DocumentResponse>.Ok(doc));
        }

        [HttpGet("{id:int}/with-items")]
        public async Task<ActionResult<DocumentResponse>> GetWithItems(int id,  CancellationToken ct, [FromQuery] bool treeView = false)
        {
            var doc = await _service.GetWithItemsAsync(id,treeView, ct);
            return doc is null ? NotFound() : Ok(ApiResponse<DocumentResponse>.Ok(doc));
        }

        [HttpGet("{id:int}/with-payments")]
        public async Task<ActionResult<DocumentResponse>> GetWithPayments(int id, CancellationToken ct, [FromQuery] bool treeView = false)
        {
            var doc = await _service.GetWithPaymentsAsync(id, treeView, ct);
            return doc is null ? NotFound() : Ok(ApiResponse<DocumentResponse>.Ok(doc));
        }

        [HttpGet("{id:int}/full")]
        public async Task<ActionResult<DocumentResponse>> GetFull(int id, CancellationToken ct, [FromQuery] bool treeView = false)
        {
            var doc = await _service.GetFullAsync(id,treeView, ct);
            return doc is null ? NotFound() : Ok(ApiResponse<DocumentResponse>.Ok(doc));
        }

        [HttpGet("by-number/{docNumber}")]
        public async Task<ActionResult<DocumentResponse>> GetByNumber(string docNumber, CancellationToken ct, [FromQuery] bool treeView = false)
        {
            var doc = await _service.GetByNumberAsync(docNumber,treeView, ct);
            return doc is null ? NotFound() : Ok(ApiResponse<DocumentResponse>.Ok(doc));
        }

        [HttpGet("vector-search/{searchText}")]
        public async Task<ActionResult<IReadOnlyList<DocumentResponse>>> Search(string searchText, CancellationToken ct, [FromQuery] bool treeView = false)
        {
            var doc = await _service.SearchAsync(searchText,treeView, ct);
            return doc is null ? NotFound() : Ok(ApiResponse < IReadOnlyList<DocumentResponse>>.Ok(doc));
        }

        [HttpGet("by-supplier/{supplierId:int}")]
        public async Task<ActionResult<IReadOnlyList<DocumentResponse>>> GetBySupplier(int supplierId, CancellationToken ct, [FromQuery] bool treeView = false)
        {
            var docs = await _service.GetBySupplierAsync(supplierId, treeView, ct);
            return docs is null ? NotFound() : Ok(ApiResponse<IReadOnlyList<DocumentResponse>>.Ok(docs));
        }

        [HttpGet("by-buyer/{buyerId:int}")]
        public async Task<ActionResult<IReadOnlyList<DocumentResponse>>> GetByBuyer(int buyerId,  CancellationToken ct, [FromQuery] bool treeView = false)
        {
            var docs = await _service.GetByBuyerAsync(buyerId,treeView, ct);
            return docs is null ? NotFound() : Ok(ApiResponse<IReadOnlyList<DocumentResponse>>.Ok(docs));
        }

        [HttpGet("by-vessel/{vesselId:int}")]
        public async Task<ActionResult<IReadOnlyList<DocumentResponse>>> GetByVessel(int vesselId, CancellationToken ct, [FromQuery] bool treeView = false)
        {
            var docs = await _service.GetByVesselAsync(vesselId,treeView, ct);
            return docs is null ? NotFound() : Ok(ApiResponse<IReadOnlyList<DocumentResponse>>.Ok(docs));
        }

        [HttpGet("last-added/{days:int}")]
        public async Task<IActionResult> GetLastAdded(int days, [FromQuery] bool treeView = false, CancellationToken ct = default)
        {
            var result = await _service.GetLastAddedAsync(days, treeView, ct);
            return result is null ? NotFound() : Ok(ApiResponse<IReadOnlyList<DocumentResponse>>.Ok(result));
        }
        [HttpGet("last-updated/{days:int}")]
        public async Task<IActionResult> GetLastUpdated(int days, [FromQuery] bool treeView = false, CancellationToken ct = default)
        {
            var result = await _service.GetLastUpdatedAsync(days, treeView, ct);
            return result is null ? NotFound() : Ok(ApiResponse<IReadOnlyList<DocumentResponse>>.Ok(result));
        }

        [HttpGet("by-voyage/{voyageId:int}")]
        public async Task<ActionResult<IReadOnlyList<DocumentResponse>>> GetByVoyage(int voyageId, CancellationToken ct, [FromQuery] bool treeView = false)
        {
            var docs = await _service.GetByVoyageAsync(voyageId, treeView, ct);
            return docs is null ? NotFound() : Ok(ApiResponse<IReadOnlyList<DocumentResponse>>.Ok(docs));
        }
        [HttpGet("by-type/{docTypeId:int}")]
        public async Task<ActionResult<IReadOnlyList<DocumentResponse>>> GetByType(int docTypeId, CancellationToken ct, [FromQuery] bool treeView = false)
        {
            var docs = await _service.GetByTypeAsync(docTypeId, treeView, ct);
            return docs is null ? NotFound() : Ok(ApiResponse<IReadOnlyList<DocumentResponse>>.Ok(docs));
        }

        [HttpGet("unpaid")]
        public async Task<ActionResult<IReadOnlyList<DocumentResponse>>> GetUnpaid(CancellationToken ct, [FromQuery] bool treeView = false)
        {
            var docs = await _service.GetUnpaidAsync(treeView, ct);
            return docs is null ? NotFound() : Ok(ApiResponse<IReadOnlyList<DocumentResponse>>.Ok(docs));
        }

        [HttpGet("unpaid/paged")]
        public async Task<ActionResult<PagedResponse<DocumentResponse>>> GetUnpaidPaged([FromQuery] PagedRequest request, [FromQuery] bool treeView = false, CancellationToken ct = default)
        { 
            return Ok(await _service.GetUnpaidPagedAsync(request, treeView, ct)); 
        }



        // All open operating documents as of today, split by days past due. No filters.
        [HttpGet("aging")]
        public async Task<ActionResult<AgingReport>> GetAging(CancellationToken ct)
        {
            var report = await _service.GetAgingAsync(ct);
            return Ok(ApiResponse<AgingReport>.Ok(report));
        }

        // Statement of account between a seller and a buyer. from/to are optional.
        [HttpGet("statement")]
        public async Task<ActionResult<StatementReport>> GetStatement(
            [FromQuery] int sellerId, [FromQuery] int buyerId,
            [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
        {
            var report = await _service.GetStatementAsync(sellerId, buyerId, from, to, ct);
            return Ok(ApiResponse<StatementReport>.Ok(report));
        }

        // GET api/documents/assets?page=1&pageSize=20&side=AssetPurchase&vesselId=3 ...
        [HttpGet("assets")]
        public async Task<ActionResult<PagedResponse<DocumentResponse>>> GetFilteredAssets(
            [FromQuery] DocumentFilterOptions options, [FromQuery] PagedRequest request, CancellationToken ct = default)
            => Ok(await _service.GetFilteredAssetsAsync(options, request, ct));

        [HttpGet("{id:int}/children")]
        public async Task<ActionResult<IReadOnlyList<DocumentResponse>>> GetChildren(int id, CancellationToken ct)
        {
            var docs = await _service.GetChildrenAsync(id, ct);
            return docs is null ? NotFound() : Ok(ApiResponse<IReadOnlyList<DocumentResponse>>.Ok(docs));
        }

        [HttpGet("tree")]
        public async Task<ActionResult<IReadOnlyList<DocumentResponse>>> GetAllAsTree(CancellationToken ct)
        {
            var tree = await _service.GetAllAsTreeAsync(ct);
            return Ok(ApiResponse<IReadOnlyList<DocumentResponse>>.Ok(tree));
        }

        [HttpGet("{id:int}/tree")]
        public async Task<ActionResult<DocumentResponse>> GetTreeByDocumentId(int id, CancellationToken ct)
        {
            var tree = await _service.GetTreeByDocumentIdAsync(id, ct);
            return tree is null ? NotFound() : Ok(ApiResponse<DocumentResponse>.Ok(tree));
        }

        // ─────────────────────────────────────────────
        // Commands
        // ─────────────────────────────────────────────

        [HttpPost]
        public async Task<ActionResult<DocumentResponse>> Create(
            [FromBody] CreateDocumentRequest request,
            CancellationToken ct)
        {
            var doc = await _service.CreateAsync(request, ct);

            return CreatedAtAction(nameof(GetById), new { id = doc.Id }, ApiResponse<DocumentResponse>.Ok(doc));
        }

        [HttpPost("batch")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<DocumentResponse>>>> CreateRange(
            [FromBody] IEnumerable<CreateDocumentRequest> requests,
            CancellationToken ct)
        {
            var commands = requests.Select(r => new CreateDocumentRequest
            {
                DocNumber = r.DocNumber,
                DocTypeId = r.DocTypeId,
                DocDate = r.DocDate,
                CurrencyId = r.CurrencyId,
                TotalAmount = r.TotalAmount,
                SupplierId = r.SupplierId,
                BuyerId = r.BuyerId,
                VesselId = r.VesselId,
                PortId = r.PortId,
                ParentDocumentId = r.ParentDocumentId,
                Reference = r.Reference,
                Side = r.Side
            });

            var result = await _service.CreateRangeAsync(commands, ct);
            return Ok(ApiResponse<IReadOnlyList<DocumentResponse>>.Ok(result));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateDocumentRequest request, CancellationToken ct)
        {
            await _service.UpdateAsync(id, request, ct);

            return NoContent();
        }

        [HttpPatch("{id:int}/link-parent")]
        public async Task<IActionResult> LinkToParent(int id, [FromBody] LinkParentRequest request, CancellationToken ct)
        {
            await _service.LinkToParentAsync(id, request.ParentDocumentId, ct);
            return NoContent();
        }

        [HttpPatch("{id:int}/unlink-parent")]
        public async Task<IActionResult> UnlinkFromParent(int id, CancellationToken ct)
        {
            await _service.UnlinkFromParentAsync(id, ct);
            return NoContent();
        }

        [HttpPatch("{id:int}/activate")]
        public async Task<IActionResult> Activate(int id, CancellationToken ct)
        {
            await _service.ActivateAsync(id, ct);
            return NoContent();
        }

        [HttpPatch("{id:int}/deactivate")]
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

        // ─────────────────────────────────────────────
        // Items
        // ─────────────────────────────────────────────

        [HttpPost("{id:int}/items")]
        public async Task<ActionResult<DocumentItemResponse>> AddItem(int id, [FromBody] AddDocumentItemRequest request, CancellationToken ct)
        {
            var item = await _service.AddItemAsync(id, request.ProductName, request.Quantity, request.UnitPrice, request.Unit, ct);
            return Ok(item);
        }

        [HttpPost("{documentId:int}/items/batch")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<DocumentItemResponse>>>> AddItemsRange(
        int documentId,
        [FromBody] IEnumerable<AddDocumentItemRequest> requests,
        CancellationToken ct)
        {
            var commands = requests.Select(r => new AddDocumentItemRequest
            {
                ProductName = r.ProductName,
                Quantity = r.Quantity,
                UnitPrice = r.UnitPrice,
                Unit = r.Unit
            });

            var result = await _service.AddItemsRangeAsync(documentId, commands, ct);
            return Ok(ApiResponse<IReadOnlyList<DocumentItemResponse>>.Ok(result));
        }

        [HttpPut("{id:int}/items/{itemId:int}")]
        public async Task<IActionResult> UpdateItem(int id, int itemId, [FromBody] UpdateDocumentItemRequest request, CancellationToken ct)
        {
            await _service.UpdateItemAsync(id, itemId, request.ProductName, request.Quantity, request.UnitPrice, request.Unit, ct);
            return NoContent();
        }

        [HttpDelete("{id:int}/items/{itemId:int}")]
        public async Task<IActionResult> RemoveItem(int id, int itemId, CancellationToken ct)
        {
            await _service.RemoveItemAsync(id, itemId, ct);
            return NoContent();
        }


        [HttpGet("item-price-history")]
        [ProducesResponseType(typeof(IReadOnlyList<PriceHistoryResponse>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<PriceHistoryResponse>>> GetPriceHistory([FromQuery] string productName, [FromQuery] DateOnly? from,
                                                                                             [FromQuery] DateOnly? to, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(productName))
                return BadRequest("Product name is required.");

            var result = await _service.GetPriceHistoryAsync(productName, from, to, cancellationToken);

            return Ok(result);
        }

        //---------------------------------------------
        // Adjustments
        //---------------------------------------------
        [RequirePermission(EntityType.DocumentAdjustment, PermissionAction.Create)]
        [HttpPost("adjustments")]
        public async Task<ActionResult<AdjustmentResponse>> AddAdjustment([FromBody] CreateAdjustmentRequest request, CancellationToken ct)
        {
            var adjustment = await _service.AddAdjustmentAsync(request, ct);
            return Ok(adjustment);
        }

        [RequirePermission(EntityType.DocumentAdjustment, PermissionAction.Update)]
        [HttpPut("adjustments/{adjustmentId:int}")]
        public async Task<ActionResult<IActionResult>> Updateadjustment(int adjustmentId, [FromBody] UpdateAdjustmentRequest request, CancellationToken ct)
        {
            var updatedAdjustment =  await _service.UpdateAdjustmentAsync(adjustmentId, request, ct);

            return Ok(updatedAdjustment);
        }
        [RequirePermission(EntityType.DocumentAdjustment, PermissionAction.Delete)]
        [HttpDelete("adjustment/{adjustmentId:int}")]
        public async Task<IActionResult> Removeadjustment(int adjustmentId, CancellationToken ct)
        {
            await _service.RemoveAdjustmentAsync(adjustmentId, ct);
            return NoContent();
        }

        [RequirePermission(EntityType.Document, PermissionAction.Create)]

        [HttpPost("extract/debug")]
        public async Task<IActionResult> ExtractDebug(IFormFile file, CancellationToken ct)
        {
            using var ms = new MemoryStream();
            await file.CopyToAsync(ms, ct);
            return Ok(await _extraction.DebugAsync(ms.ToArray(), ct));
        }

        [RequirePermission(EntityType.Document, PermissionAction.Create)]
        [HttpPost("extract")]
        [RequestSizeLimit(100 * 1024 * 1024)]
        public async Task<IActionResult> Extract([FromForm] List<IFormFile> files, CancellationToken ct)
        {
            var input = new List<ExtractionFile>();

            foreach (var file in files)
            {
                using var ms = new MemoryStream();
                await file.CopyToAsync(ms, ct);
                input.Add(new ExtractionFile(file.FileName, ms.ToArray()));
            }

            return Ok(await _extraction.ExtractAsync(input, ct));
        }
    }
}
