using Marilog.Contracts.Common;
using Marilog.Infrastructure.Helpers.Seeding;
using Marilog.Infrastructure.Helpers.UserIdentity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.BackRestorControllers
{
    // Developer tool: rewrites Resources/SeedData from the current database.
    // Development only, so an installed server never writes into its own folder.
    [ApiController]
    [Route("api/seed-data")]
    [Authorize(Policy = AuthPolicies.SuperAdmin)]
    public class SeedDataController : ControllerBase
    {
        private readonly IWebHostEnvironment _env;

        public SeedDataController(IWebHostEnvironment env) => _env = env;

        [HttpPost("export")]
        public async Task<IActionResult> Export(CancellationToken ct)
        {
            if (!_env.IsDevelopment())
                return NotFound();

            var folder = DataSeeder.Folder(_env.ContentRootPath);
            await DataSeeder.ExportAsync(HttpContext.RequestServices, folder, ct);
            return Ok(ApiResponse<string>.Ok(folder, null));
        }
    }
}