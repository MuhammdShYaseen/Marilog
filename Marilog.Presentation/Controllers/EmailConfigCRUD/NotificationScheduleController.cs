using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.EmailNotificationDTOs;
using Marilog.Contracts.Interfaces.Services.EmailNotificationConfig;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.EmailConfigCRUD
{
    [ApiController]
    [Route("api/email-notifications/schedule")]
    public sealed class NotificationScheduleController : ControllerBase
    {
        private readonly INotificationSchedule _notificationSchedule;

        public NotificationScheduleController(INotificationSchedule notificationSchedule)
        {
            _notificationSchedule = notificationSchedule;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<NotificationScheduleOptions>>> GetAsync(CancellationToken cancellationToken)
        {
            var schedule = await _notificationSchedule.GetAsync(cancellationToken);

            return Ok(ApiResponse<NotificationScheduleOptions>.Ok(schedule));
        }

        [HttpPut]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> SaveAsync([FromBody] NotificationScheduleOptions options, CancellationToken cancellationToken)
        {
            await _notificationSchedule.SaveAsync(options, cancellationToken);
            return NoContent();
        }

        [HttpGet("next-execution")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<ActionResult<ApiResponse<DateTimeOffset>>> GetNextExecutionAsync(CancellationToken cancellationToken)
        {
            var nextExecution = await _notificationSchedule.GetNextExecutionAsync(DateTimeOffset.UtcNow, cancellationToken);

            if (nextExecution is null)
                return NoContent();

            return Ok(ApiResponse<DateTimeOffset>.Ok(nextExecution.Value));
        }
    }
}