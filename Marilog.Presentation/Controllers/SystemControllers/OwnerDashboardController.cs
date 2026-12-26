using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Infrastructure.Helpers.UserIdentity;
using Marilog.Kernel.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    [ApiController]
    [Route("api/owner/dashboard")]
    public class OwnerDashboardController : ControllerBase
    {
        private readonly IOwnerDashboardService _service;

        public OwnerDashboardController(IOwnerDashboardService service)
        {
            _service = service;
        }

        [RequirePermission(AppScreen.OwnerDashboard)]
        [HttpGet]
        public async Task<ActionResult<ApiResponse<OwnerDashboardResponse>>> Get(CancellationToken ct)
            => Ok(ApiResponse<OwnerDashboardResponse>.Ok(await _service.GetAsync(ct)));
    }
}