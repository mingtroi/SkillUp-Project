using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.DTOs;
using SkillUp.Application.Services;
using System.Security.Claims;

namespace SkillUp.Api.Controllers
{
    /// <summary>
    /// Progress Management
    /// APIs for tracking learning progress for courses and learning paths
    /// </summary>
    [ApiController]
    [Route("api/progress")]
    [Authorize]
    [Tags("Progress Management")]
    public class ProgressController : ControllerBase
    {
        private readonly IProgressService _progressService;
        private readonly ILogger<ProgressController> _logger;

        public ProgressController(IProgressService progressService, ILogger<ProgressController> logger)
        {
            _progressService = progressService;
            _logger = logger;
        }

        /// <summary>
        /// Get course progress
        /// </summary>
        [HttpGet("courses/{courseId}")]
        public async Task<ActionResult<CourseProgressDto>> GetCourseProgress(int courseId)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var result = await _progressService.GetCourseProgressAsync(userId, courseId);
            return Ok(result);
        }

        /// <summary>
        /// Update course progress
        /// </summary>
        //[HttpPut("courses/{courseId}")]
        //public async Task<ActionResult<CourseProgressDto>> UpdateCourseProgress(int courseId, [FromBody] UpdateCourseProgressRequest request)
        //{
        //    var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        //    var result = await _progressService.UpsertCourseProgressAsync(userId, courseId, request);
        //    return Ok(result);
        //}

        /// <summary>
        /// Get lesson progress for current user
        /// </summary>
        [HttpGet("lessons/{lessonId}")]
        public async Task<ActionResult<LessonProgressDto>> GetLessonProgress(int lessonId)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var result = await _progressService.GetLessonProgressAsync(userId, lessonId);
            return Ok(result);
        }

        /// <summary>
        /// Get sub-lesson progress for current user
        /// </summary>
        [HttpGet("sub-lessons/{subLessonId}")]
        public async Task<ActionResult<SubLessonProgressDto>> GetSubLessonProgress(int subLessonId)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var result = await _progressService.GetSubLessonProgressAsync(userId, subLessonId);
            return Ok(result);
        }

        /// <summary>
        /// Mark/unmark a sub-lesson as completed
        /// </summary>
        [HttpPut("sub-lessons/{subLessonId}")]
        public async Task<ActionResult<LearningProgressSnapshotDto>> UpdateSubLessonProgress(
            int subLessonId,
            [FromBody] UpdateSubLessonProgressRequest request)
        {
            if (request == null)
            {
                return BadRequest("Payload không hợp lệ");
            }

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var result = await _progressService.UpdateSubLessonProgressAsync(userId, subLessonId, request);
            return Ok(result);
        }

        /// <summary>
        /// Get learning path progress summary
        /// </summary>
        [HttpGet("learning-paths/{learningPathId}")]
        public async Task<ActionResult<LearningPathProgressSummary>> GetLearningPathSummary(int learningPathId)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var result = await _progressService.GetLearningPathSummaryAsync(userId, learningPathId);
            return Ok(result);
        }
    }
}


