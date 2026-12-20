using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Reports.DocumentReports;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Infrastructure.Helpers.UserIdentity;
using Marilog.Kernel.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.SystemControllers
{
    [ApiController]
    [Route("api/operations/dashboard")]

    public class OperationsDashboardController
         : ControllerBase
    {
        private readonly IOperationsDashboardService _service;

        public OperationsDashboardController(IOperationsDashboardService service)
        {
            _service = service;
        }


        [RequirePermission(AppScreen.OperationalDashboard)]
        [HttpGet]
        public async Task<ActionResult<ApiResponse<OperationsDashboardResponse>>>Get(CancellationToken ct)
        {
            var data = await _service.GetAsync(ct);

            return Ok(ApiResponse<OperationsDashboardResponse>.Ok(data));
        }


        [RequirePermission(AppScreen.FinancialDashboard)]
        [HttpGet("financial-summary")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<FinancialChartPointResponse>>>> GetFinancialSummary(
        [FromQuery] DocumentFilterOptions options, CancellationToken ct)
        {
            var data = await _service.GetFinancialSummaryAsync(options, ct);
            return Ok(ApiResponse<IReadOnlyList<FinancialChartPointResponse>>.Ok(data));
        }


        [RequirePermission(AppScreen.OperationalDashboard)]
        [HttpGet("voyage-summary")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<VoyageChartPointResponse>>>> GetVoyageSummary(
                       [FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] List<int> vesselIds, CancellationToken ct)
        {
            var data = await _service.GetVoyageSummaryAsync(from, to, vesselIds, ct);
            return Ok(ApiResponse<IReadOnlyList<VoyageChartPointResponse>>.Ok(data));
        }
        [Authorize]
        [HttpGet("currency-ticker")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<CurrencyTickerItemResponse>>>> GetCurrencyTicker(CancellationToken ct)
            => Ok(ApiResponse<IReadOnlyList<CurrencyTickerItemResponse>>.Ok(await _service.GetCurrencyTickerAsync(ct)));
    }
}
