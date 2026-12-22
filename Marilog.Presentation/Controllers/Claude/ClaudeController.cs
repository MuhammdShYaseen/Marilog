using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.ClaudeDTOs;
using Marilog.Contracts.Interfaces.Services.Claude;
using Marilog.Infrastructure.Helpers.UserIdentity;
using Marilog.Presentation.Claude;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marilog.Presentation.Controllers.Claude
{
    // Each user manages only their own key. The switch is super admin only.
    [ApiController]
    [Route("api/claude")]
    public sealed class ClaudeController(IClaudeConnectionService service, ApiDocs docs) : ControllerBase
    {
        [Authorize]
        [HttpGet]
        public async Task<ActionResult<ApiResponse<ClaudeConnectionResponse>>> Get(CancellationToken ct)
            => Ok(ApiResponse<ClaudeConnectionResponse>.Ok(data: await service.GetAsync(ct)));

        [Authorize(Policy = AuthPolicies.SuperAdmin)]
        [HttpPut("enabled")]
        public async Task<IActionResult> SetEnabled([FromBody] SetClaudeEnabledRequest request, CancellationToken ct)
        {
            await service.SetEnabledAsync(request.Enabled, ct);
            return NoContent();
        }

        [Authorize]
        [HttpPost("key")]
        public async Task<ActionResult<ApiResponse<ClaudeKeyResponse>>> CreateKey(CancellationToken ct)
            => Ok(ApiResponse<ClaudeKeyResponse>.Ok(data: await service.CreateKeyAsync(ct)));

        [Authorize]
        [HttpDelete("key")]
        public async Task<IActionResult> RevokeKey(CancellationToken ct)
        {
            await service.RevokeKeyAsync(ct);
            return NoContent();
        }

        // The installation file for Claude, with this Marilog's address in it (never the key).
        [Authorize]
        [HttpGet("download")]
        public async Task<IActionResult> Download(CancellationToken ct)
            => ClaudePackage.Exists
                ? File(await ClaudePackage.CreateAsync($"{Request.Scheme}://{Request.Host}", ct),
                       "application/octet-stream", ClaudePackage.FileName)
                : NotFound("This Marilog was built without the file for Claude.");

        // Opened with the key, not the sign-in: shows that the key works and whose it is.
        [Authorize(AuthenticationSchemes = ClaudeKeyHandler.SchemeName)]
        [HttpGet("check")]
        public ActionResult<ApiResponse<string>> Check()
            => Ok(ApiResponse<string>.Ok(data: User.Identity!.Name!));

        // The API in short text, for Claude (its tool api_docs).
        [Authorize]
        [HttpGet("docs")]
        public ContentResult Docs([FromQuery] string? search) => Content(docs.Describe(search), "text/plain");
    }
}
