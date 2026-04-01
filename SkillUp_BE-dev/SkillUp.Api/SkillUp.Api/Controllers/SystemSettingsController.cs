using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.DTOs;
using SkillUp.Application.Services;
using System.Security.Claims;

namespace SkillUp.Api.Controllers
{
    [ApiController]
    [Route("api/settings")]
    [Authorize(Roles = "Admin")]
    public class SystemSettingsController : ControllerBase
    {
        private readonly ISystemSettingService _service;
        private readonly ILogger<SystemSettingsController> _logger;

        public SystemSettingsController(ISystemSettingService service, ILogger<SystemSettingsController> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <summary>
        /// Get AI API Key (masked)
        /// GET /api/settings/ai-key
        /// </summary>
        [HttpGet("ai-key")]
        public async Task<ActionResult<AiSettingsResponse>> GetAiApiKey()
        {
            try
            {
                var result = await _service.GetAiApiKeyAsync();
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting AI API key");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Update AI API Key
        /// PUT /api/settings/ai-key
        /// </summary>
        [HttpPut("ai-key")]
        public async Task<ActionResult<AiSettingsResponse>> UpdateAiApiKey([FromBody] UpdateAiApiKeyRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.ApiKey))
                    return BadRequest("API Key cannot be empty");

                // Get current user ID
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim))
                    return Unauthorized("Cannot determine user");

                var userId = int.Parse(userIdClaim);

                var result = await _service.UpdateAiApiKeyAsync(request, userId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating AI API key");
                return StatusCode(500, "Internal server error");
            }
        }
    }
}
