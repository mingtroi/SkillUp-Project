using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.DTOs;
using SkillUp.Application.Services;
using SkillUp.Application.Exceptions;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace SkillUp.Api.Controllers
{
    /// <summary>
    /// Learning Path Enrollment Management
    /// All routes under /api/learning-path-enrollments
    /// </summary>
    [ApiController]
    [Route("api/learning-path-enrollments")]
    [Authorize]
    [Tags("Learning Path Enrollments")]
    public class LearningPathEnrollmentsController : ControllerBase
    {
        private readonly ILearningPathEnrollmentService _service;
        private readonly ILogger<LearningPathEnrollmentsController> _logger;

        public LearningPathEnrollmentsController(ILearningPathEnrollmentService service, ILogger<LearningPathEnrollmentsController> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <summary>
        /// Enroll user to a learning path
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<LearningPathEnrollmentDto>> Enroll([FromBody] CreateLearningPathEnrollmentDto dto)
        {
            // Log request để debug
            _logger.LogInformation("Enroll request received: LearningPathId={LearningPathId}, UserId={UserId}, EnrollmentType={EnrollmentType}",
                dto?.LearningPathId, dto?.UserId, dto?.EnrollmentType);

            try
            {
                // Validate request body
                if (dto == null)
                {
                    _logger.LogWarning("Enroll request: Request body is null");
                    return BadRequest(new
                    {
                        error = "ValidationError",
                        message = "Request body cannot be null"
                    });
                }

                // Validate LearningPathId
                if (dto.LearningPathId <= 0)
                {
                    _logger.LogWarning("Enroll request: Invalid LearningPathId={LearningPathId}", dto.LearningPathId);
                    return BadRequest(new
                    {
                        error = "ValidationError",
                        message = "LearningPathId must be greater than 0"
                    });
                }

                // Get current user from token
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim))
                {
                    _logger.LogWarning("Enroll request: Cannot determine user from token");
                    return Unauthorized("Cannot determine user");
                }

                if (!int.TryParse(userIdClaim, out var currentUserId))
                {
                    _logger.LogError("Enroll request: Invalid userIdClaim format: {UserIdClaim}", userIdClaim);
                    return BadRequest(new
                    {
                        error = "ValidationError",
                        message = "Invalid user ID format in token"
                    });
                }

                // If userId not provided in request, enroll current user
                if (dto.UserId == 0)
                {
                    dto.UserId = currentUserId;
                }

                // Validate UserId after setting from token
                if (dto.UserId <= 0)
                {
                    return BadRequest(new
                    {
                        error = "ValidationError",
                        message = "UserId phải lớn hơn 0"
                    });
                }

                // Admin/Manager/Lecturer can enroll other users
                // Regular users (Employee/User role) can only enroll themselves
                var canEnrollOthers = User.IsInRole("Admin") || User.IsInRole("Manager") || User.IsInRole("Lecturer");

                if (!canEnrollOthers && dto.UserId != currentUserId)
                {
                    return Forbid();
                }

                // Validation: Employee tự enroll Learning Path - check hasActiveAssignment
                if (!canEnrollOthers && dto.UserId == currentUserId)
                {
                    var user = await _service.GetUserAsync(currentUserId);
                    if (user != null && user.HasActiveAssignment)
                    {
                        // Check lại để chắc chắn (tránh race condition)
                        var hasActive = await _service.HasActiveAssignmentsAsync(currentUserId);
                        
                        if (hasActive)
                        {
                            return BadRequest(new
                            {
                                error = "ActiveAssignment",
                                message = "You have active learning path assignments. Please complete them first before enrolling in additional learning paths."
                            });
                        }
                        else
                        {
                            // Đồng bộ lại field nếu bị lệch
                            await _service.SyncHasActiveAssignmentAsync(currentUserId);
                        }
                    }
                }

                // Nếu Manager/Admin assign learning path, set EnrollmentType = "assigned"
                if (canEnrollOthers && dto.UserId != currentUserId)
                {
                    dto.EnrollmentType = "assigned";
                }

                _logger.LogInformation("Enroll: Calling service with UserId={UserId}, LearningPathId={LearningPathId}, EnrollmentType={EnrollmentType}",
                    dto.UserId, dto.LearningPathId, dto.EnrollmentType);

                var result = await _service.EnrollAsync(dto);
                
                _logger.LogInformation("Enroll: Successfully created enrollment {EnrollmentId} for UserId={UserId}, LearningPathId={LearningPathId}",
                    result.LearningPathEnrollmentId, dto.UserId, dto.LearningPathId);

                return CreatedAtAction(nameof(GetById), new { id = result.LearningPathEnrollmentId }, result);
            }
            catch (Application.Exceptions.InsufficientLevelException ex)
            {
                _logger.LogWarning("Enroll: Insufficient level - UserId={UserId}, LearningPathId={LearningPathId}, UserLevel={UserLevel}, RequiredLevel={RequiredLevel}",
                    dto?.UserId, dto?.LearningPathId, ex.UserLevel, ex.RequiredLevel);
                return BadRequest(new
                {
                    error = "InsufficientLevel",
                    message = ex.Message,
                    userLevel = ex.UserLevel,
                    requiredLevel = ex.RequiredLevel
                });
            }
            catch (Application.Exceptions.NotFoundException ex)
            {
                _logger.LogWarning("Enroll: Resource not found - ResourceType={ResourceType}, ResourceId={ResourceId}, UserId={UserId}, LearningPathId={LearningPathId}",
                    ex.ResourceType, ex.ResourceId, dto?.UserId, dto?.LearningPathId);
                return NotFound(new
                {
                    error = "NotFound",
                    message = ex.Message,
                    resourceType = ex.ResourceType,
                    resourceId = ex.ResourceId
                });
            }
            catch (Application.Exceptions.DuplicateException ex)
            {
                _logger.LogWarning("Enroll: Duplicate enrollment - UserId={UserId}, LearningPathId={LearningPathId}, FieldName={FieldName}",
                    dto?.UserId, dto?.LearningPathId, ex.FieldName);
                return Conflict(new
                {
                    error = "Duplicate",
                    message = ex.Message,
                    resourceType = ex.ResourceType,
                    fieldName = ex.FieldName,
                    fieldValue = ex.FieldValue
                });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Enroll: Invalid operation - UserId={UserId}, LearningPathId={LearningPathId}",
                    dto?.UserId, dto?.LearningPathId);
                return BadRequest(new
                {
                    error = "InvalidOperation",
                    message = ex.Message
                });
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException dbEx)
            {
                _logger.LogError(dbEx, "Enroll: Database error - UserId={UserId}, LearningPathId={LearningPathId}, InnerException={InnerException}",
                    dto?.UserId, dto?.LearningPathId, dbEx.InnerException?.Message);
                
                // Check for specific database errors
                var innerException = dbEx.InnerException;
                if (innerException != null && innerException.Message.Contains("FOREIGN KEY"))
                {
                    return BadRequest(new
                    {
                        error = "DatabaseError",
                        message = "Invalid reference: User or Learning Path does not exist"
                    });
                }
                if (innerException != null && (innerException.Message.Contains("UNIQUE") || innerException.Message.Contains("duplicate")))
                {
                    return Conflict(new
                    {
                        error = "Duplicate",
                        message = "User is already enrolled in this learning path"
                    });
                }

                return StatusCode(500, new
                {
                    error = "DatabaseError",
                    message = "An error occurred while saving to database. Please check logs for details."
                });
            }
            catch (FormatException ex)
            {
                _logger.LogError(ex, "Enroll: Format error - UserId={UserId}, LearningPathId={LearningPathId}",
                    dto?.UserId, dto?.LearningPathId);
                return BadRequest(new
                {
                    error = "ValidationError",
                    message = "Invalid data format in request"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Enroll: Unexpected error - UserId={UserId}, LearningPathId={LearningPathId}, ExceptionType={ExceptionType}, Message={Message}, StackTrace={StackTrace}",
                    dto?.UserId, dto?.LearningPathId, ex.GetType().Name, ex.Message, ex.StackTrace);
                return StatusCode(500, new
                {
                    error = "InternalServerError",
                    message = "An unexpected error occurred. Please contact support if the issue persists."
                });
            }
        }

        /// <summary>
        /// Get current authenticated user's learning path enrollments
        /// </summary>
        [HttpGet("my-enrollments")]
        public async Task<ActionResult<IEnumerable<LearningPathEnrollmentDto>>> GetMyEnrollments()
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim))
                    return Unauthorized("Cannot determine user");

                var userId = int.Parse(userIdClaim);
                var enrollments = await _service.GetByUserAsync(userId);

                return Ok(enrollments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user's enrollments");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get enrollments for a specific user
        /// </summary>
        [HttpGet("user/{userId}")]
        [Authorize(Roles = "Admin,Manager,Lecturer")]
        public async Task<ActionResult<IEnumerable<LearningPathEnrollmentDto>>> GetByUserId(int userId)
        {
            try
            {
                var enrollments = await _service.GetByUserAsync(userId);
                return Ok(enrollments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user enrollments for userId {UserId}", userId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get all enrollments with detailed information (for Manager dashboard)
        /// Supports pagination and search by userName, userEmail, or learningPathName
        /// </summary>
        [HttpGet("all")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<PagedDetailedEnrollmentsDto>> GetAllDetailed(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null,
            [FromQuery] string? dateFrom = null,
            [FromQuery] string? dateTo = null)
        {
            try
            {
                // Validate pagination parameters
                if (page < 1) page = 1;
                if (pageSize < 1 || pageSize > 100) pageSize = 10;

                var result = await _service.GetAllDetailedEnrollmentsAsync(page, pageSize, search, dateFrom, dateTo);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all detailed enrollments");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Export User Progress Tracking to Excel
        /// </summary>
        [HttpGet("export-excel")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<IActionResult> ExportToExcel(
            [FromQuery] string? search = null,
            [FromQuery] string? enrollmentType = null,
            [FromQuery] string? dateFrom = null,
            [FromQuery] string? dateTo = null)
        {
            try
            {
                var fileBytes = await _service.ExportToExcelAsync(search, enrollmentType, dateFrom, dateTo);
                var fileName = $"user-progress-tracking-{DateTime.UtcNow:yyyy-MM-dd}.xlsx";
                
                return File(fileBytes, 
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", 
                    fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting user progress tracking to Excel");
                return StatusCode(500, "Internal server error");
            }
        }

        // DEPRECATED: Frontend no longer uses this endpoint (removed 3 statistics cards)
        // Keeping for backward compatibility, but can be removed in future
        /// <summary>
        /// [DEPRECATED] Get enrollment statistics for Manager dashboard
        /// Returns total, active, and completed enrollment counts
        /// </summary>
        /*
        [HttpGet("statistics")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<LearningPathEnrollmentStatisticsDto>> GetStatistics()
        {
            try
            {
                var statistics = await _service.GetStatisticsAsync();
                return Ok(statistics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting enrollment statistics");
                return StatusCode(500, "Internal server error");
            }
        }
        */

        /// <summary>
        /// Get a specific enrollment by ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<LearningPathEnrollmentDto>> GetById(int id)
        {
            try
            {
                var enrollment = await _service.GetAsync(id);
                if (enrollment == null)
                    return NotFound("Enrollment not found");

                // Check authorization: user can only see their own enrollments
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var isAdmin = User.IsInRole("Admin");
                var isManager = User.IsInRole("Manager");
                var isLecturer = User.IsInRole("Lecturer");

                if (!isAdmin && !isManager && !isLecturer)
                {
                    if (string.IsNullOrEmpty(userIdClaim) || int.Parse(userIdClaim) != enrollment.UserId)
                        return Forbid();
                }

                return Ok(enrollment);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting enrollment {Id}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Delete (soft delete) an enrollment - Xóa thật sự, dành cho admin
        /// </summary>
        [HttpDelete("{enrollmentId}")]
        [Authorize(Roles = "Admin,Manager,Lecturer")]
        public async Task<IActionResult> Delete(int enrollmentId)
        {
            try
            {
                var success = await _service.DeleteAsync(enrollmentId);
                if (!success)
                    return NotFound("Enrollment not found");

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting enrollment {Id}", enrollmentId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Toggle enrollment active status - Tắt/bật enrollment (unenroll/re-enroll)
        /// </summary>
        [HttpPatch("{enrollmentId}/toggle-active")]
        [Authorize(Roles = "Admin,Manager,Lecturer")]
        public async Task<IActionResult> ToggleActive(int enrollmentId, [FromBody] ToggleActiveRequest request)
        {
            try
            {
                var success = await _service.ToggleActiveAsync(enrollmentId, request.IsActive);
                if (!success)
                    return NotFound("Enrollment not found");

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling enrollment active status {Id}", enrollmentId);
                return StatusCode(500, "Internal server error");
            }
        }
    }

    // DTOs
    public class ToggleActiveRequest
    {
        public bool IsActive { get; set; }
    }
}



