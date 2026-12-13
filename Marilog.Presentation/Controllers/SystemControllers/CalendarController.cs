using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Infrastructure.Helpers.UserIdentity;
using Marilog.Infrastructure.Models.Identity;
using Marilog.Kernel.Enumerations;
using Marilog.Kernel.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    // Open to every signed-in user; each kind of entry is filtered by the user's read permissions.
    [ApiController]
    [Route("api/calendar")]
    [Authorize]
    public class CalendarController : ControllerBase
    {
        private readonly ICalendarService _service;
        private readonly UserManager<User> _userManager;
        private readonly UserPermissionReader _permissionReader;

        public CalendarController(ICalendarService service, UserManager<User> userManager, UserPermissionReader permissionReader)
        {
            _service = service;
            _userManager = userManager;
            _permissionReader = permissionReader;
        }

        // GET api/calendar?from=2026-12-01&to=2027-01-11
        [HttpGet]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<CalendarItemResponse>>>> Get(
            [FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct)
        {
            var result = await _service.GetAsync(from, to, await ReadableTypesAsync(ct), ct);
            return Ok(ApiResponse<IReadOnlyList<CalendarItemResponse>>.Ok(result));
        }

        // Same rule as NotificationsController.ReadableTypesAsync
        private async Task<IReadOnlyCollection<EntityType>> ReadableTypesAsync(CancellationToken ct)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null || !user.IsActive) return [];

            var permissions = await _permissionReader.GetAsync(user, ct);
            return Enum.GetValues<EntityType>()
                .Where(t => permissions.Can(PermissionTargetKind.Entity, (int)PermissionCatalog.PermissionOwner(t), PermissionAction.Read))
                .ToList();
        }
    }
}