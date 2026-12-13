using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Requests.ReminderDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    // Permissions: EntityType.Reminder by convention. Each user only ever sees and changes their own reminders.
    [ApiController]
    [Route("api/reminders")]
    public class RemindersController : ControllerBase
    {
        private readonly IReminderService _service;

        public RemindersController(IReminderService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<ReminderResponse>>>> GetMine(CancellationToken ct)
            => Ok(ApiResponse<IReadOnlyList<ReminderResponse>>.Ok(await _service.GetMineAsync(ct)));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ApiResponse<ReminderResponse>>> GetById(int id, CancellationToken ct)
        {
            var reminder = await _service.GetByIdAsync(id, ct)
                ?? throw new KeyNotFoundException($"Reminder {id} not found.");
            return Ok(ApiResponse<ReminderResponse>.Ok(reminder));
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponse<ReminderResponse>>> Create([FromBody] ReminderRequest request, CancellationToken ct)
            => Ok(ApiResponse<ReminderResponse>.Ok(await _service.CreateAsync(request, ct)));

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] ReminderRequest request, CancellationToken ct)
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