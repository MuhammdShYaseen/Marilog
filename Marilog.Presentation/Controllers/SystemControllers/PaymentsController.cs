using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Requests.DocumentDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Infrastructure.Helpers.UserIdentity;
using Marilog.Kernel.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    [ApiController]
    [Route("api/documents/{documentId:int}")]
    public class PaymentsController : ControllerBase
    {
        private readonly IPaymentService _service;

        public PaymentsController(IPaymentService service)
        {
            _service = service;
        }
        [RequirePermission(EntityType.Payment, PermissionAction.Create)]
        [HttpPost("payments")]
        public async Task<ActionResult<ApiResponse<PaymentResponse>>> AddPayment(int documentId, [FromBody] AddPaymentRequest request, CancellationToken ct)
        {
            var payment = await _service.AddPaymentAsync(documentId, request, ct);
            return Ok(ApiResponse<PaymentResponse>.Ok(payment));
        }


        [RequirePermission(EntityType.Payment, PermissionAction.Create)]
        [HttpPost("payments/offset")]
        public async Task<IActionResult> Offset(int documentId, [FromBody] OffsetPaymentRequest request, CancellationToken ct)
        {
            await _service.OffsetAsync(documentId, request, ct);
            return NoContent();
        }

        [RequirePermission(EntityType.Payment, PermissionAction.Update)]
        [HttpPut("payments/{paymentId:int}")]
        public async Task<ActionResult<ApiResponse<PaymentResponse>>> UpdatePayment(int documentId, int paymentId, [FromBody] UpdatePaymentRequest request, CancellationToken ct)
        {
            var payment = await _service.UpdatePaymentAsync(documentId, paymentId, request, ct);
            return Ok(ApiResponse<PaymentResponse>.Ok(payment));
        }

        [RequirePermission(EntityType.Payment, PermissionAction.Delete)]
        [HttpDelete("payment/{paymentId:int}")]
        public async Task<IActionResult> RemovePayment(int documentId, int paymentId, CancellationToken ct)
        {
            await _service.RemovePaymentAsync(documentId, paymentId, ct);
            return NoContent();
        }
    }
}
