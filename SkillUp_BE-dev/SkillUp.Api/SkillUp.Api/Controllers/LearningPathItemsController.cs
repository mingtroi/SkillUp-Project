using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.DTOs;
using SkillUp.Application.Services;
using SkillUp.Application.Exceptions;

namespace SkillUp.Api.Controllers
{
    /// <summary>
    /// Learning Path Item Management
    /// APIs for managing courses within learning paths
    /// </summary>
    [ApiController]
    [Route("api/learning-path-items")]
    [Authorize]
    [Tags("Learning Path Management")]
    public class LearningPathItemsController : ControllerBase
    {
        private readonly ILearningPathItemService _learningPathItemService;
        private readonly ILogger<LearningPathItemsController> _logger;

        public LearningPathItemsController(
            ILearningPathItemService learningPathItemService,
            ILogger<LearningPathItemsController> logger)
        {
            _learningPathItemService = learningPathItemService;
            _logger = logger;
        }

        /// <summary>
        /// Update learning path item
        /// </summary>
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Manager,Lecturer")]
        public async Task<ActionResult<LearningPathItemResponse>> UpdateLearningPathItem(
            int id,
            [FromBody] UpdateLearningPathItemDto dto)
        {
            try
            {
                var item = await _learningPathItemService.UpdateLearningPathItemAsync(id, dto);
                if (item == null)
                    return NotFound("Learning path item not found");

                return Ok(item);
            }
            catch (ConflictException ex)
            {
                return Conflict(new
                {
                    error = "Conflict",
                    message = ex.Message,
                    conflictType = ex.ConflictType,
                    conflictValue = ex.ConflictValue
                });
            }
            catch (NotFoundException ex)
            {
                return NotFound(new
                {
                    error = "NotFound",
                    message = ex.Message,
                    resourceType = ex.ResourceType,
                    resourceId = ex.ResourceId
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    error = "InvalidOperation",
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating learning path item {ItemId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Reorder learning path item
        /// </summary>
        [HttpPatch("{id}/order")]
        [Authorize(Roles = "Admin,Manager,Lecturer")]
        public async Task<IActionResult> ReorderLearningPathItem(
            int id,
            [FromBody] ReorderLearningPathItemDto dto)
        {
            try
            {
                var success = await _learningPathItemService.ReorderLearningPathItemAsync(id, dto);
                if (!success)
                    return NotFound("Learning path item not found");

                return NoContent();
            }
            catch (ConflictException ex)
            {
                return Conflict(new
                {
                    error = "Conflict",
                    message = ex.Message,
                    conflictType = ex.ConflictType,
                    conflictValue = ex.ConflictValue
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    error = "InvalidOperation",
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reordering learning path item {ItemId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Delete learning path item
        /// </summary>
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,Manager,Lecturer")]
        public async Task<IActionResult> DeleteLearningPathItem(int id)
        {
            try
            {
                var success = await _learningPathItemService.DeleteLearningPathItemAsync(id);
                if (!success)
                    return NotFound("Learning path item not found");

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting learning path item {ItemId}", id);
                return StatusCode(500, "Internal server error");
            }
        }
    }
}
