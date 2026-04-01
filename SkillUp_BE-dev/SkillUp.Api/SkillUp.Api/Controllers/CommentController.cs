using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.DTOs;
using SkillUp.Application.Services;
using System.Security.Claims;

namespace SkillUp.Api.Controllers
{
    /// <summary>
    /// Comment Management
    /// APIs for managing comments on feedbacks
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Tags("Feedback Management")]
    public class CommentController : ControllerBase
    {
        private readonly ICommentService _commentService;
        private readonly ILogger<CommentController> _logger;

        public CommentController(ICommentService commentService, ILogger<CommentController> logger)
        {
            _commentService = commentService;
            _logger = logger;
        }

        /// <summary>
        /// Get comments by feedback
        /// </summary>
        [HttpGet("feedback/{feedbackId}")]
        public async Task<ActionResult<List<CommentDto>>> GetCommentsByFeedback(int feedbackId)
        {
            try
            {
                var comments = await _commentService.GetCommentsByFeedbackIdAsync(feedbackId);
                return Ok(comments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting comments for feedback {FeedbackId}", feedbackId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get comment detail
        /// </summary>
        [HttpGet("{commentId}")]
        public async Task<ActionResult<CommentDto>> GetComment(int commentId)
        {
            try
            {
                var comment = await _commentService.GetCommentByIdAsync(commentId);
                if (comment == null)
                    return NotFound($"Không tìm thấy comment với ID {commentId}");

                return Ok(comment);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting comment {CommentId}", commentId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Create new comment
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<CommentDto>> CreateComment([FromBody] CreateCommentDto createCommentDto)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                // gọi đến service để tạo comment, cũng truyền userId từ token vào và CreteateCommentDto từ body vào 
                var comment = await _commentService.CreateCommentAsync(createCommentDto, userId);
                
                if (comment == null)
                    return BadRequest("Không thể tạo comment. Vui lòng kiểm tra lại thông tin.");

                return CreatedAtAction(nameof(GetComment), new { commentId = comment.CommentId }, comment);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating comment");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        ///// Update comment
        ///// </summary>
        //[HttpPut("{commentId}")]
        //public async Task<ActionResult<CommentDto>> UpdateComment(int commentId, [FromBody] UpdateCommentDto updateCommentDto)
        //{
        //    try
        //    {
        //        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        //        var comment = await _commentService.UpdateCommentAsync(commentId, updateCommentDto, userId);
                
        //        if (comment == null)
        //            return NotFound($"Không tìm thấy comment với ID {commentId} hoặc bạn không có quyền chỉnh sửa");

        //        return Ok(comment);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error updating comment {CommentId}", commentId);
        //        return StatusCode(500, "Internal server error");
        //    }
        //}

        /// <summary>
        /// Delete comment
        /// </summary>
        [HttpDelete("{commentId}")]
        public async Task<ActionResult> DeleteComment(int commentId)
        {
            try
            {
                // check UserId từ cái token được gửi vào
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

                // xóa đi cái comment với commentId và userId truyền vào
                var result = await _commentService.DeleteCommentAsync(commentId, userId);
                
                if (!result)
                    return NotFound($"Không tìm thấy comment với ID {commentId} hoặc bạn không có quyền xóa");

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting comment {CommentId}", commentId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Restore deleted comment
        /// </summary>
        [HttpPost("{commentId}/restore")]
        public async Task<ActionResult> RestoreComment(int commentId)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var result = await _commentService.RestoreCommentAsync(commentId, userId);
                
                if (!result)
                    return NotFound($"Không tìm thấy comment với ID {commentId} hoặc bạn không có quyền khôi phục");

                return Ok("Comment đã được khôi phục thành công");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring comment {CommentId}", commentId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get my comments
        /// </summary>
        [HttpGet("my-comments")]
        public async Task<ActionResult<List<CommentDto>>> GetMyComments()
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var comments = await _commentService.GetCommentsByUserIdAsync(userId);
                return Ok(comments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user comments");
                return StatusCode(500, "Internal server error");
            }
        }
    }
}
