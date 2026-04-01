using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.DTOs;
using SkillUp.Application.Services;

namespace SkillUp.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Lookup Management")]
    public class LookupsController : ControllerBase
    {
        private readonly ILookupService _lookupService;
        private readonly ILogger<LookupsController> _logger;

        public LookupsController(ILookupService lookupService, ILogger<LookupsController> logger)
        {
            _lookupService = lookupService;
            _logger = logger;
        }

        #region CourseTypes

        [HttpGet("course-types")]
        [AllowAnonymous]
        // gọi ra toàn bộ các course type, có thể bao gồm tất cả, cả active lẫn inactive
        public async Task<ActionResult<IEnumerable<CourseTypeLookupDto>>> GetCourseTypes([FromQuery] bool includeInactive = false)
        {
            // gọi đến cái service để lấy dữ liệu
            var result = await _lookupService.GetCourseTypesAsync(includeInactive);
            return Ok(result);
        }

        [HttpGet("course-types/{id:int}")]
        [AllowAnonymous]
        public async Task<ActionResult<CourseTypeLookupDto>> GetCourseType(int id)
        {
            var item = await _lookupService.GetCourseTypeByIdAsync(id);
            if (item == null)
            {
                return NotFound();
            }
            return Ok(item);
        }

        [HttpPost("course-types")]
        [Authorize(Roles = "Admin,Manager")]
        // được dung để tạo ra 1 cái coursetype mới
        public async Task<ActionResult<CourseTypeLookupDto>> CreateCourseType([FromBody] CreateCourseTypeLookupDto dto)
        {
            try
            {
                // gọi ra các cái 
                var created = await _lookupService.CreateCourseTypeAsync(dto);
                return CreatedAtAction(nameof(GetCourseType), new { id = created.CourseTypeId }, created);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating course type");
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpPut("course-types/{id:int}")]
        [Authorize(Roles = "Admin,Manager")]
        // cập nhật một course type
        public async Task<ActionResult<CourseTypeLookupDto>> UpdateCourseType(int id, [FromBody] UpdateCourseTypeLookupDto dto)
        {
            // cũng truyền vào id và dto(chỉ có trường title cập nhật từ dto)
            try
            {
                // gọi đến service để cập nhật
                var updated = await _lookupService.UpdateCourseTypeAsync(id, dto);
                if (updated == null)
                {
                    return NotFound();
                }
                return Ok(updated);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating course type {CourseTypeId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpDelete("course-types/{id:int}")]
        [Authorize(Roles = "Admin,Manager")]
        //api delete courseType
        public async Task<IActionResult> DeleteCourseType(int id)
        {
            try
            {
                // gọi đến cái service soft delete, cũng vẫn truyền vào cái id của course cần xóa
                var deleted = await _lookupService.SoftDeleteCourseTypeAsync(id);
                if (!deleted)
                {
                    return NotFound();
                }
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting course type {CourseTypeId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpPatch("course-types/{id:int}/activate")]
        [Authorize(Roles = "Admin,Manager")]
        // được dùng để active hoặc deactivate một course type
        public async Task<ActionResult<CourseTypeLookupDto>> ToggleCourseTypeActive(int id, [FromBody] ActivateLookupRequest request)
        {
            try
            {
                // gọi đến service để thay đổi trạng thái active, đồng thời cũng truyền vào id và trạng thái isActive mới
                var updated = await _lookupService.ToggleCourseTypeActiveAsync(id, request.IsActive);
                if (updated == null)
                {
                    return NotFound();
                }
                return Ok(updated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling course type active status {CourseTypeId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        #endregion

        #region UserLevels

        [HttpGet("user-levels")]
        [AllowAnonymous]
        // gọi ra các user level, có thể bao gồm cả inactive lẫn active
        public async Task<ActionResult<IEnumerable<UserLevelLookupDto>>> GetUserLevels([FromQuery] bool includeInactive = false)
        {
            // gọi đến service để lấy dữ liệu
            var result = await _lookupService.GetUserLevelsAsync(includeInactive);
            return Ok(result);
        }

        [HttpGet("user-levels/{id:int}")]
        [AllowAnonymous]
        public async Task<ActionResult<UserLevelLookupDto>> GetUserLevel(int id)
        {
            var item = await _lookupService.GetUserLevelByIdAsync(id);
            if (item == null)
            {
                return NotFound();
            }
            return Ok(item);
        }

        [HttpPost("user-levels")]
        [Authorize(Roles = "Admin,Manager")]
        // được dùng để tạo ra 1 cái level mới cho user
        public async Task<ActionResult<UserLevelLookupDto>> CreateUserLevel([FromBody] CreateUserLevelLookupDto dto)
        {
            try
            {
                // gọi đến service để tạo mới
                var created = await _lookupService.CreateUserLevelAsync(dto);
                return CreatedAtAction(nameof(GetUserLevel), new { id = created.LevelId }, created);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating user level");
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpPut("user-levels/{id:int}")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<UserLevelLookupDto>> UpdateUserLevel(int id, [FromBody] UpdateUserLevelLookupDto dto)
        {
            try
            {
                var updated = await _lookupService.UpdateUserLevelAsync(id, dto);
                if (updated == null)
                {
                    return NotFound();
                }
                return Ok(updated);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user level {LevelId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpDelete("user-levels/{id:int}")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<IActionResult> DeleteUserLevel(int id)
        {
            try
            {
                var deleted = await _lookupService.SoftDeleteUserLevelAsync(id);
                if (!deleted)
                {
                    return NotFound();
                }
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user level {LevelId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpPatch("user-levels/{id:int}/activate")]
        [Authorize(Roles = "Admin,Manager")]
        //api activate hoặc deactivate user level
        public async Task<ActionResult<UserLevelLookupDto>> ToggleUserLevelActive(int id, [FromBody] ActivateLookupRequest request)
        {
            try
            {
                // gọi đến service để thay đổi trạng thái active, đồng thời truyền vào id và trạng thái isActive mới( tương tự như course type)
                var updated = await _lookupService.ToggleUserLevelActiveAsync(id, request.IsActive);
                if (updated == null)
                {
                    return NotFound();
                }
                return Ok(updated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling user level active status {LevelId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        #endregion
    }
}

