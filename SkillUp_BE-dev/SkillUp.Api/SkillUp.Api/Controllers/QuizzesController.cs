using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.DTOs;
using SkillUp.Application.Services;
using SkillUp.Application.Exceptions;
using System.Security.Claims;

namespace SkillUp.Api.Controllers
{
    /// <summary>
    /// Quiz Management
    /// APIs for managing quizzes, questions, and quiz attempts
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Quiz Management")]
    public class QuizzesController : ControllerBase
    {
        private readonly IQuizService _quizService;

        public QuizzesController(IQuizService quizService)
        {
            _quizService = quizService;
        }

        /// <summary>
        /// Get paginated quizzes
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<ActionResult<PagedResult<QuizDto>>> GetQuizzes(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null)
        {
            var result = await _quizService.GetQuizzesAsync(page, pageSize, search);
            return Ok(result);
        }

        /// <summary>
        /// Get quiz detail
        /// </summary>
        [HttpGet("{quizId}")]
        [Authorize]
        public async Task<ActionResult<QuizDto>> GetQuiz(int quizId)
        {
            var quiz = await _quizService.GetQuizByIdAsync(quizId);
            if (quiz == null)
                return NotFound($"Không tìm thấy quiz với ID {quizId}");

            return Ok(quiz);
        }

        /// <summary>
        /// Get quiz by course ID (1 course = 1 quiz)
        /// </summary>
        [HttpGet("by-course/{courseId}")]
        [Authorize]
        public async Task<ActionResult<QuizDto>> GetQuizByCourse(int courseId)
        {
            var quiz = await _quizService.GetQuizByCourseIdAsync(courseId);
            if (quiz == null)
                return NotFound($"Không tìm thấy quiz cho khóa học với ID {courseId}");

            return Ok(quiz);
        }

        /// <summary>
        /// Create new quiz (1 course can only have 1 quiz)
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<ActionResult<QuizDto>> CreateQuiz([FromBody] CreateQuizDto createQuizDto)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var quiz = await _quizService.CreateQuizAsync(createQuizDto, userId);

                return CreatedAtAction(nameof(GetQuiz), new { quizId = quiz!.QuizId }, quiz);
            }
            catch (DuplicateException ex)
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
                return BadRequest(new
                {
                    error = "InvalidOperation",
                    message = ex.Message
                });
            }
        }

        /// <summary>
        /// Update quiz
        /// </summary>
        [HttpPut("{quizId}")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<ActionResult<QuizDto>> UpdateQuiz(int quizId, [FromBody] UpdateQuizDto updateQuizDto)
        {
            try
            {
                var quiz = await _quizService.UpdateQuizAsync(quizId, updateQuizDto);
                if (quiz == null)
                    return NotFound($"Không tìm thấy quiz với ID {quizId}");

                return Ok(quiz);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    error = "InvalidOperation",
                    message = ex.Message
                });
            }
        }

        /// <summary>
        /// Delete quiz
        /// </summary>
        [HttpDelete("{quizId}")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<ActionResult> DeleteQuiz(int quizId)
        {
            try
            {
                var result = await _quizService.DeleteQuizAsync(quizId);
                if (!result)
                    return NotFound($"Không tìm thấy quiz với ID {quizId}");

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    error = "InvalidOperation",
                    message = ex.Message
                });
            }
        }

        /// <summary>
        /// Restore deleted quiz
        /// </summary>
        [HttpPatch("{quizId}/restore")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<ActionResult> RestoreQuiz(int quizId)
        {
            var result = await _quizService.RestoreQuizAsync(quizId);
            if (!result)
                return NotFound($"Không tìm thấy quiz đã xóa với ID {quizId}");

            return NoContent();
        }

        /// <summary>
        /// Get quiz questions
        /// </summary>
        [HttpGet("{quizId}/questions")]
        [Authorize]
        public async Task<ActionResult<List<QuestionDto>>> GetQuizQuestions(int quizId)
        {
            var questions = await _quizService.GetQuestionsByQuizIdAsync(quizId);
            return Ok(questions);
        }

        /// <summary>
        /// Create new question
        /// </summary>
        [HttpPost("{quizId}/questions")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<ActionResult<QuestionDto>> CreateQuestion(int quizId, [FromBody] CreateQuestionDto request)
        {
            request.QuizId = quizId;
            var question = await _quizService.CreateQuestionAsync(request);

            return CreatedAtAction(nameof(GetQuestion), new { questionId = question!.QuestionId }, question);
        }

        /// <summary>
        /// Batch create questions
        /// </summary>
        [HttpPost("{quizId}/questions/batch")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<ActionResult<List<QuestionDto>>> BatchCreateQuestions(int quizId, [FromBody] BatchCreateQuestionsDto batchDto)
        {
            var questions = await _quizService.BatchCreateQuestionsAsync(quizId, batchDto.Questions);
            return Ok(questions);
        }

        /// <summary>
        /// Sync all questions (batch create + update + delete in one API call)
        /// </summary>
        [HttpPut("{quizId}/questions/sync")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<ActionResult<List<QuestionDto>>> SyncQuestions(int quizId, [FromBody] SyncQuestionsDto syncDto)
        {
            try
            {
                var questions = await _quizService.SyncQuestionsAsync(quizId, syncDto);
                return Ok(questions);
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
        }

        /// <summary>
        /// Get question detail
        /// </summary>
        [HttpGet("questions/{questionId}")]
        [Authorize]
        public async Task<ActionResult<QuestionDto>> GetQuestion(int questionId)
        {
            var question = await _quizService.GetQuestionByIdAsync(questionId);
            if (question == null)
                return NotFound($"Không tìm thấy câu hỏi với ID {questionId}");

            return Ok(question);
        }

        /// <summary>
        /// Update question
        /// </summary>
        [HttpPut("questions/{questionId}")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<ActionResult<QuestionDto>> UpdateQuestion(int questionId, [FromBody] UpdateQuestionDto updateQuestionDto)
        {
            try
            {
                var question = await _quizService.UpdateQuestionAsync(questionId, updateQuestionDto);
                if (question == null)
                    return NotFound($"Không tìm thấy câu hỏi với ID {questionId}");

                return Ok(question);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    error = "InvalidOperation",
                    message = ex.Message
                });
            }
        }

        /// <summary>
        /// Delete question
        /// </summary>
        [HttpDelete("questions/{questionId}")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<ActionResult> DeleteQuestion(int questionId)
        {
            try
            {
                var result = await _quizService.DeleteQuestionAsync(questionId);
                if (!result)
                    return NotFound($"Không tìm thấy câu hỏi với ID {questionId}");

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    error = "InvalidOperation",
                    message = ex.Message
                });
            }
        }

        /// <summary>
        /// Get question answer options
        /// </summary>
        [HttpGet("questions/{questionId}/options")]
        [Authorize]
        public async Task<ActionResult<List<AnswerOptionDto>>> GetQuestionOptions(int questionId)
        {
            var options = await _quizService.GetAnswerOptionsByQuestionIdAsync(questionId);
            return Ok(options);
        }

        /// <summary>
        /// Create new answer option
        /// </summary>
        [HttpPost("questions/{questionId}/options")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<ActionResult<AnswerOptionDto>> CreateAnswerOption(int questionId, [FromBody] CreateAnswerOptionDto createAnswerOptionDto)
        {
            var option = await _quizService.CreateAnswerOptionAsync(questionId, createAnswerOptionDto);
            return CreatedAtAction(nameof(GetAnswerOption), new { optionId = option!.OptionId }, option);
        }

        /// <summary>
        /// Get answer option detail
        /// </summary>
        [HttpGet("options/{optionId}")]
        [Authorize]
        public async Task<ActionResult<AnswerOptionDto>> GetAnswerOption(int optionId)
        {
            var options = await _quizService.GetAnswerOptionsByQuestionIdAsync(optionId);
            var option = options.FirstOrDefault();
            if (option == null)
                return NotFound($"Không tìm thấy đáp án với ID {optionId}");

            return Ok(option);
        }

        /// <summary>
        /// Update answer option
        /// </summary>
        [HttpPut("options/{optionId}")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<ActionResult<AnswerOptionDto>> UpdateAnswerOption(int optionId, [FromBody] UpdateAnswerOptionDto updateAnswerOptionDto)
        {
            try
            {
                var option = await _quizService.UpdateAnswerOptionAsync(optionId, updateAnswerOptionDto);
                if (option == null)
                    return NotFound($"Không tìm thấy đáp án với ID {optionId}");

                return Ok(option);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    error = "InvalidOperation",
                    message = ex.Message
                });
            }
        }

        /// <summary>
        /// Delete answer option
        /// </summary>
        [HttpDelete("options/{optionId}")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<ActionResult> DeleteAnswerOption(int optionId)
        {
            try
            {
                var result = await _quizService.DeleteAnswerOptionAsync(optionId);
                if (!result)
                    return NotFound($"Không tìm thấy đáp án với ID {optionId}");

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    error = "InvalidOperation",
                    message = ex.Message
                });
            }
        }

        /// <summary>
        /// Start quiz attempt
        /// </summary>
        [HttpPost("{quizId}/start")]
        [Authorize]
        public async Task<ActionResult<QuizAttemptDto>> StartQuizAttempt(int quizId)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            
            try
            {
                var attempt = await _quizService.StartQuizAttemptAsync(quizId, userId);
                if (attempt == null)
                    return NotFound($"Không tìm thấy quiz với ID {quizId}");

                return Ok(attempt);
            }
            catch (AttemptLimitExceededException ex)
            {
                return BadRequest(new
                {
                    error = "AttemptLimitExceeded",
                    message = ex.Message,
                    attemptLimit = ex.AttemptLimit,
                    currentAttempts = ex.CurrentAttempts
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
        }

        /// <summary>
        /// Submit quiz attempt
        /// </summary>
        [HttpPost("attempts/{attemptId}/submit")]
        [Authorize]
        public async Task<ActionResult<QuizAttemptDto>> SubmitQuizAttempt(int attemptId, [FromBody] SubmitQuizAttemptDto submitDto)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            
            var attempt = await _quizService.SubmitQuizAttemptAsync(attemptId, submitDto, userId);
            if (attempt == null)
                return NotFound($"Không tìm thấy attempt với ID {attemptId} hoặc đã nộp bài");

            return Ok(attempt);
        }

        /// <summary>
        /// Get user quiz attempts
        /// </summary>
        [HttpGet("attempts")]
        [Authorize]
        public async Task<ActionResult<List<QuizAttemptDto>>> GetUserQuizAttempts([FromQuery] int? quizId = null)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var attempts = await _quizService.GetUserQuizAttemptsAsync(userId, quizId);
            return Ok(attempts);
        }

        /// <summary>
        /// Get quiz attempt detail
        /// </summary>
        [HttpGet("attempts/{attemptId}")]
        [Authorize]
        public async Task<ActionResult<QuizAttemptDto>> GetQuizAttempt(int attemptId)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var attempt = await _quizService.GetQuizAttemptByIdAsync(attemptId, userId);
            if (attempt == null)
                return NotFound($"Không tìm thấy attempt với ID {attemptId}");

            return Ok(attempt);
        }

        /// <summary>
        /// Get quiz summary
        /// </summary>
        [HttpGet("{quizId}/summary")]
        [Authorize]
        public async Task<ActionResult<QuizSummaryDto>> GetQuizSummary(int quizId)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var summary = await _quizService.GetQuizSummaryAsync(quizId, userId);
            if (summary == null)
                return NotFound($"Không tìm thấy quiz với ID {quizId}");

            return Ok(summary);
        }
    }
}
