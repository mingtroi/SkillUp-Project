using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.DTOs;
using SkillUp.Application.Services;
using System.Security.Claims;

namespace SkillUp.Api.Controllers
{
    /// <summary>
    /// Feedback Management
    /// APIs for managing course feedbacks
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Tags("Feedback Management")]
    public class FeedbackController : ControllerBase
    {
        private readonly IFeedbackService _feedbackService;
        private readonly ILogger<FeedbackController> _logger;

        public FeedbackController(IFeedbackService feedbackService, ILogger<FeedbackController> logger)
        {
            _feedbackService = feedbackService;
            _logger = logger;
        }

        /// <summary>
        /// Get paginated feedbacks
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<PagedResult<FeedbackDto>>> GetFeedbacks(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null,
            [FromQuery] int? courseId = null)
        {
            try
            {
                var result = await _feedbackService.GetFeedbacksAsync(page, pageSize, search, courseId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting feedbacks");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get feedback detail
        /// </summary>
        [HttpGet("{feedbackId}")]
        public async Task<ActionResult<FeedbackDto>> GetFeedback(int feedbackId)
        {
            try
            {
                var feedback = await _feedbackService.GetFeedbackByIdAsync(feedbackId);
                if (feedback == null)
                    return NotFound($"Không tìm thấy feedback với ID {feedbackId}");

                return Ok(feedback);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting feedback {FeedbackId}", feedbackId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Create new feedback
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<FeedbackDto>> CreateFeedback([FromBody] CreateFeedbackDto createFeedbackDto)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                // truyền userId từ token vào và cả dto từ body để tạo feedback
                var feedback = await _feedbackService.CreateFeedbackAsync(createFeedbackDto, userId);
                
                if (feedback == null)
                    return BadRequest("Không thể tạo feedback. Vui lòng kiểm tra lại thông tin.");

                return CreatedAtAction(nameof(GetFeedback), new { feedbackId = feedback.FeedbackId }, feedback);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating feedback");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Update feedback
        /// </summary>
        //[HttpPut("{feedbackId}")]
        //public async Task<ActionResult<FeedbackDto>> UpdateFeedback(int feedbackId, [FromBody] UpdateFeedbackDto updateFeedbackDto)
        //{
        //    try
        //    {
        //        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        //        var feedback = await _feedbackService.UpdateFeedbackAsync(feedbackId, updateFeedbackDto, userId);
                
        //        if (feedback == null)
        //            return NotFound($"Không tìm thấy feedback với ID {feedbackId} hoặc bạn không có quyền chỉnh sửa");

        //        return Ok(feedback);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error updating feedback {FeedbackId}", feedbackId);
        //        return StatusCode(500, "Internal server error");
        //    }
        //}

        /// <summary>
        /// Delete feedback
        /// </summary>
        [HttpDelete("{feedbackId}")]
        public async Task<ActionResult> DeleteFeedback(int feedbackId)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                // gọi service để xóa feedback, cũng truyền userId để xác định người xóa và feedbackId để biết feedback nào cần xóa
                var result = await _feedbackService.DeleteFeedbackAsync(feedbackId, userId);
                
                if (!result)
                    return NotFound($"Không tìm thấy feedback với ID {feedbackId} hoặc bạn không có quyền xóa");

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting feedback {FeedbackId}", feedbackId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Restore deleted feedback
        /// </summary>
        [HttpPost("{feedbackId}/restore")]
        public async Task<ActionResult> RestoreFeedback(int feedbackId)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var result = await _feedbackService.RestoreFeedbackAsync(feedbackId, userId);
                
                if (!result)
                    return NotFound($"Không tìm thấy feedback với ID {feedbackId} hoặc bạn không có quyền khôi phục");

                return Ok("Feedback đã được khôi phục thành công");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring feedback {FeedbackId}", feedbackId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get feedbacks by course
        /// </summary>
        //[HttpGet("course/{courseId}")]
        //public async Task<ActionResult<List<FeedbackDto>>> GetFeedbacksByCourse(int courseId)
        //{
        //    try
        //    {
        //        var feedbacks = await _feedbackService.GetFeedbacksByCourseIdAsync(courseId);
        //        return Ok(feedbacks);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error getting feedbacks for course {CourseId}", courseId);
        //        return StatusCode(500, "Internal server error");
        //    }
        //}

        /// <summary>
        /// Get my feedbacks
        /// </summary>
        //[HttpGet("my-feedbacks")]
        //public async Task<ActionResult<List<FeedbackDto>>> GetMyFeedbacks()
        //{
        //    try
        //    {
        //        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        //        var feedbacks = await _feedbackService.GetFeedbacksByUserIdAsync(userId);
        //        return Ok(feedbacks);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error getting user feedbacks");
        //        return StatusCode(500, "Internal server error");
        //    }
        //}
    }
}
