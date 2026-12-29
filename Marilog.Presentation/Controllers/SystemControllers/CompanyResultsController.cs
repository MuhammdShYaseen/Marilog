using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Infrastructure.Helpers.UserIdentity;
using Marilog.Kernel.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    [ApiController]
    [Route("api/company-results")]
    public class CompanyResultsController : ControllerBase
    {
        private readonly ICompanyResultService _service;

        public CompanyResultsController(ICompanyResultService service) => _service = service;

        [RequirePermission(AppScreen.CompanyResults)]
        [HttpGet("{companyId:int}")]
        public async Task<ActionResult<ApiResponse<CompanyResultResponse>>> Get(int companyId,
            [FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] int currencyId, CancellationToken ct)
            => Ok(ApiResponse<CompanyResultResponse>.Ok(await _service.GetAsync(companyId, from, to, currencyId, ct)));
    }
}
