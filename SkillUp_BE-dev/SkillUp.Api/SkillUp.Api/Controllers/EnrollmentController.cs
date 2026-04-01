using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.DTOs;
using SkillUp.Application.Services;

namespace SkillUp.Api.Controllers
{
    /// <summary>
    /// Enrollment Management
    /// APIs for managing course enrollments
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Tags("Enrollment Management")]
    public class EnrollmentController : ControllerBase
    {
        private readonly IEnrollmentService _enrollmentService;
        private readonly ILogger<EnrollmentController> _logger;

        public EnrollmentController(IEnrollmentService enrollmentService, ILogger<EnrollmentController> logger)
        {
            _enrollmentService = enrollmentService;
            _logger = logger;
        }

        /// <summary>
        /// Get paginated enrollments
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Employee,Admin")] //Admin de test
        public async Task<IActionResult> Get()
        {
            try
            {
                var enrollments = await _enrollmentService.GetAllEnrollmentAsync();
                return Ok(enrollments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting enrollments");
                return StatusCode(500, "Internal server error");
            }
        }
        /// <summary>
        /// Get enrollment detail
        /// </summary>
        //[HttpGet("{id}")]
        //public async Task<IActionResult> GetEnrollById(int id)
        //{
        //    try
        //    {
        //        var enrollment = await _enrollmentService.GetEnrollmentByIdAsync(id);
        //        if (enrollment == null)
        //            return NotFound();
        //        return Ok(enrollment);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error getting enrollment {EnrollmentId}", id);
        //        return StatusCode(500, "Internal server error");
        //    }
        //}


        /// <summary>
        /// Create new enrollment
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "Employee,Manager")] //Admin de test
        public async Task<IActionResult> Post([FromBody] CreateEnrollmentDto dto)
        {
            //cái này cần try catch để bắt các exception từ service ném lên
            //createEnrollmentDto chỉ cần có userId và courseId
            try
            {
                var enrollment = await _enrollmentService.CreateEnrollmentAsync(dto);
                return CreatedAtAction(nameof(Get), new { id = enrollment.EnrollmentId }, enrollment);
            }
            catch (Application.Exceptions.InsufficientLevelException ex)
            {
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
                _logger.LogWarning(ex, "Invalid operation while creating enrollment");
                return BadRequest(new
                {
                    error = "InvalidOperation",
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating enrollment");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Update enrollment progress
        /// </summary>
        //[HttpPatch("{id}/progress")]
        //[Authorize(Roles = "Employee,Admin")] //Admin de test
        //public async Task<IActionResult> UpdateProgress(int id, [FromBody] UpdateEnrollmentDto dto)
        //{
        //    var result = await _enrollmentService.UpdateEnrollmentProgressAsync(id, dto);
        //    return result == null ? NotFound() : Ok(result);
        //}

        /// <summary>
        /// Delete enrollment
        /// </summary>
        //[HttpDelete("{id}")]
        //[Authorize(Roles = "Employee,Admin")] //Admin de test
        //public async Task<IActionResult> Delete(int id)
        //{
        //    var success = await _enrollmentService.DeleteEnrollmentAsync(id);
        //    return success ? NoContent() : NotFound();
        //}

        /// <summary>
        /// Lấy danh sách các course mà user đã enroll
        /// </summary>
        //[HttpGet("user/{userId}")]
        //[Authorize(Roles = "Employee,Admin")]
        //public async Task<IActionResult> GetEnrollmentsByUserId(int userId)
        //{
        //    try
        //    {
        //        var enrollments = await _enrollmentService.GetEnrollmentsByUserIdAsync(userId);
        //        return Ok(enrollments);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error getting enrollments for user {UserId}", userId);
        //        return StatusCode(500, "Internal server error");
        //    }
        //}

    }
}
