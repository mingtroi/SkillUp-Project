using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillUp.Application.DTOs;
using SkillUp.Application.Services;
using SkillUp.Application.Interfaces;
using SkillUp.Application.Exceptions;
using System.Security.Claims;

namespace SkillUp.Api.Controllers
{
    /// <summary>
    /// Learning Path Management
    /// APIs for managing learning paths and learning path items
    /// </summary>
    [ApiController]
    [Route("api/learning-paths")]
    [Authorize]
    [Tags("Learning Path Management")]
    public class LearningPathsController : ControllerBase
    {
        private readonly ILearningPathService _learningPathService;
        private readonly ILearningPathItemService _learningPathItemService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<LearningPathsController> _logger;

        public LearningPathsController(
            ILearningPathService learningPathService,
            ILearningPathItemService learningPathItemService,
            IUnitOfWork unitOfWork,
            ILogger<LearningPathsController> logger)
        {
            _learningPathService = learningPathService;
            _learningPathItemService = learningPathItemService;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        /// <summary>
        /// Get paginated learning paths
        /// </summary>
        /// <param name="q">Search query for name</param>
        /// <param name="page">Page number (default: 1)</param>
        /// <param name="pageSize">Items per page (default: 20, max: 100)</param>
        /// <param name="sortBy">Sort field: learningPathId, name, createdAt, updatedAt (default: learningPathId)</param>
        /// <param name="sortOrder">Sort order: asc or desc (default: asc)</param>
        [HttpGet]
        public async Task<ActionResult<PagedResult<LearningPathResponse>>> GetLearningPaths(
            [FromQuery] string? q = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? sortBy = "learningPathId",
            [FromQuery] string? sortOrder = "asc")
        {
            try
            {
                if (page < 1) page = 1;
                if (pageSize < 1 || pageSize > 100) pageSize = 20;

                var result = await _learningPathService.GetLearningPathsAsync(q, page, pageSize, sortBy, sortOrder);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting learning paths");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get learning path statistics for Manager dashboard
        /// </summary>
        [HttpGet("statistics")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<object>> GetStatistics()
        {
            try
            {
                // 1. Get total paths và active paths
                var allPaths = await _unitOfWork.LearningPaths
                    .GetQueryable()
                    .Where(lp => !lp.IsDeleted)
                    .ToListAsync();

                var totalPaths = allPaths.Count;
                var activePaths = allPaths.Count(lp => lp.Status == Domain.Enums.LearningPathStatus.Active);

                // 2. Get all enrollments
                var allEnrollments = await _unitOfWork.LearningPathEnrollments
                    .GetQueryable()
                    .Include(e => e.LearningPath)
                        .ThenInclude(lp => lp.LearningPathItems)
                    .Where(e => !e.IsDeleted)
                    .ToListAsync();

                // 3. Count unique enrolled users
                var totalEnrolledUsers = allEnrollments
                    .Select(e => e.UserId)
                    .Distinct()
                    .Count();

                // 4. Calculate average completion rate
                decimal averageCompletionRate = 0;
                if (allEnrollments.Any())
                {
                    var progressPctList = new List<decimal>();
                    
                    foreach (var enrollment in allEnrollments)
                    {
                        var courseIds = enrollment.LearningPath.LearningPathItems
                            .Select(lpi => lpi.CourseId).ToList();
                        
                        if (courseIds.Any())
                        {
                            var progressList = await _unitOfWork.LearningProgresses
                                .GetQueryable()
                                .Where(lp =>
                                    courseIds.Contains(lp.CourseId) &&
                                    lp.UserId == enrollment.UserId &&
                                    !lp.IsDeleted
                                )
                                .ToListAsync();
                            
                            var totalProgress = progressList.Sum(lp => lp.ProgressPct);
                            var enrollmentProgress = totalProgress / courseIds.Count;
                            progressPctList.Add(enrollmentProgress);
                        }
                    }
                    
                    averageCompletionRate = progressPctList.Any()
                        ? Math.Round(progressPctList.Average(), 2)
                        : 0;
                }

                var stats = new
                {
                    totalPaths,
                    activePaths,
                    totalEnrolledUsers,
                    averageCompletionRate
                };

                return Ok(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting learning path statistics");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get learning path detail
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<LearningPathResponse>> GetLearningPath(int id)
        {
            try
            {
                var learningPath = await _learningPathService.GetLearningPathByIdAsync(id);
                if (learningPath == null)
                    return NotFound("Learning path not found or has been deleted");

                return Ok(learningPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting learning path {LearningPathId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Create new learning path
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "Admin,Manager,Lecturer")]
        public async Task<ActionResult<LearningPathResponse>> CreateLearningPath([FromBody] CreateLearningPathDto dto)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim))
                    return Unauthorized("Cannot determine creator");

                var createdBy = int.Parse(userIdClaim);
                var learningPath = await _learningPathService.CreateLearningPathAsync(dto, createdBy);
                
                return CreatedAtAction(nameof(GetLearningPath), new { id = learningPath.LearningPathId }, learningPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating learning path");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Update learning path
        /// </summary>
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Manager,Lecturer")]
        public async Task<ActionResult<LearningPathResponse>> UpdateLearningPath(int id, [FromBody] UpdateLearningPathDto dto)
        {
            try
            {
                var learningPath = await _learningPathService.UpdateLearningPathAsync(id, dto);
                if (learningPath == null)
                    return NotFound("Learning path not found or has been deleted");

                return Ok(learningPath);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating learning path {LearningPathId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Update learning path status (Active/Inactive)
        /// </summary>
        [HttpPatch("{id}/status")]
        [Authorize(Roles = "Admin,Manager,Lecturer")]
        public async Task<IActionResult> UpdateLearningPathStatus(int id, [FromBody] UpdateLearningPathStatusDto dto)
        {
            try
            {
                var success = await _learningPathService.UpdateStatusAsync(id, dto.Status);
                if (!success)
                    return NotFound("Learning path not found or has been deleted");

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating learning path status {LearningPathId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Delete learning path (soft delete)
        /// </summary>
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,Manager,Lecturer")]
        public async Task<IActionResult> DeleteLearningPath(int id)
        {
            try
            {
                var success = await _learningPathService.DeleteLearningPathAsync(id);
                if (!success)
                    return NotFound("Learning path not found or has been deleted");

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting learning path {LearningPathId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Restore deleted learning path
        /// </summary>
        [HttpPatch("{id}/restore")]
        [Authorize(Roles = "Admin,Manager,Lecturer")]
        public async Task<IActionResult> RestoreLearningPath(int id)
        {
            try
            {
                var success = await _learningPathService.RestoreLearningPathAsync(id);
                if (!success)
                    return NotFound("Learning path not found or is not deleted");

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring learning path {LearningPathId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get learning path items with user's progress
        /// </summary>
        [HttpGet("{learningPathId}/items")]
        public async Task<ActionResult<IEnumerable<LearningPathItemResponse>>> GetLearningPathItems(
            int learningPathId,
            [FromQuery] string order = "asc")
        {
            try
            {
                if (order.ToLower() != "asc" && order.ToLower() != "desc")
                    order = "asc";

                // Get current user ID (if authenticated)
                int? userId = null;
                if (User.Identity?.IsAuthenticated == true)
                {
                    var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                    if (!string.IsNullOrEmpty(userIdClaim) && int.TryParse(userIdClaim, out int parsedUserId))
                    {
                        userId = parsedUserId;
                    }
                }

                // Service sẽ populate progress nếu có userId
                var items = await _learningPathItemService.GetLearningPathItemsAsync(learningPathId, order, userId);
                return Ok(items);
            }
            catch (InvalidOperationException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting learning path items for {LearningPathId}", learningPathId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Create new learning path item
        /// </summary>
        [HttpPost("{learningPathId}/items")]
        [Authorize(Roles = "Admin,Manager,Lecturer")]
        public async Task<ActionResult<LearningPathItemResponse>> CreateLearningPathItem(
            int learningPathId,
            [FromBody] CreateLearningPathItemDto dto)
        {
            try
            {
                var item = await _learningPathItemService.CreateLearningPathItemAsync(learningPathId, dto);
                return CreatedAtAction(nameof(GetLearningPathItems), new { learningPathId }, item);
            }
            catch (Application.Exceptions.ConflictException ex)
            {
                return Conflict(new
                {
                    error = "Conflict",
                    message = ex.Message,
                    conflictType = ex.ConflictType,
                    conflictValue = ex.ConflictValue
                });
            }
            catch (Application.Exceptions.NotFoundException ex)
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
                _logger.LogError(ex, "Error creating learning path item for {LearningPathId}", learningPathId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get learning path progress summary for current user
        /// Calculates progress based on completed courses in the path
        /// </summary>
        [HttpGet("{learningPathId}/progress/summary")]
        public async Task<ActionResult<object>> GetProgressSummary(int learningPathId)
        {
            try
            {
                // Get current user ID
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Unauthorized(new { message = "User ID not found in token" });
                }

                // Get learning path items với progress đã được tính (bao gồm quiz check)
                var items = await _learningPathItemService.GetLearningPathItemsAsync(learningPathId, "asc", userId);
                var itemsList = items.ToList();

                var totalCourses = itemsList.Count;
                var mandatoryCourses = itemsList.Count(i => i.IsMandatory);

                if (totalCourses == 0)
                {
                    return Ok(new
                    {
                        totalCourses = 0,
                        completedCourses = 0,
                        mandatoryCourses = 0,
                        completedMandatory = 0,
                        overallProgress = 0.0,
                        status = "NotStarted"
                    });
                }

                // Sử dụng enrollmentStatus từ items (đã được tính real-time với quiz)
                var completedCourses = itemsList.Count(i => i.EnrollmentStatus == "Completed");
                
                var mandatoryItems = itemsList.Where(i => i.IsMandatory).ToList();
                var completedMandatory = mandatoryItems.Count(i => i.EnrollmentStatus == "Completed");
                
                // Check failed chỉ trong mandatory courses
                var hasFailedMandatory = mandatoryItems.Any(i => i.EnrollmentStatus == "Failed");

                // Calculate overall progress (chỉ từ mandatory courses)
                decimal overallProgress;
                if (mandatoryItems.Any())
                {
                    overallProgress = Math.Round(mandatoryItems.Average(i => i.ProgressPct), 2);
                }
                else
                {
                    overallProgress = Math.Round(itemsList.Average(i => i.ProgressPct), 2);
                }

                // Determine status dựa trên mandatory courses
                string status;
                if (hasFailedMandatory)
                {
                    status = "Failed";
                }
                else if (completedMandatory >= mandatoryCourses && mandatoryCourses > 0)
                {
                    status = "Completed";
                }
                else if (itemsList.Any(i => i.ProgressPct > 0))
                {
                    status = "InProgress";
                }
                else
                {
                    status = "NotStarted";
                }

                var summary = new
                {
                    totalCourses,
                    completedCourses,
                    mandatoryCourses,
                    completedMandatory,
                    overallProgress,
                    status
                };

                return Ok(summary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting progress summary for learning path {LearningPathId}", learningPathId);
                return StatusCode(500, "Internal server error");
            }
        }
    }
}
