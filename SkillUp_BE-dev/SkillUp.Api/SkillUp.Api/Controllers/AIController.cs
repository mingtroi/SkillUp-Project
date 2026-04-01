using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.Services;

namespace SkillUp.Api.Controllers
{
    /// <summary>
    /// AI Chatbot and AI-powered features
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Tags("AI Assistant")]
    public class AIController : ControllerBase
    {
        private readonly IAIService _aiService;
        private readonly ILogger<AIController> _logger;

        public AIController(IAIService aiService, ILogger<AIController> logger)
        {
            _aiService = aiService;
            _logger = logger;
        }

        /// <summary>
        /// Chat with AI assistant
        /// </summary>
        /// <param name="request">Chat request with message and optional conversation history</param>
        /// <returns>AI response</returns>
        [HttpPost("chat")]
        [Authorize]
        public async Task<ActionResult<ChatResponse>> Chat([FromBody] ChatRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.Message))
                {
                    return BadRequest(new { message = "Message không được để trống" });
                }

                var response = await _aiService.ChatAsync(
                    request.Message,
                    request.ConversationHistory,
                    request.Context
                );

                return Ok(new ChatResponse
                {
                    Response = response,
                    Timestamp = DateTime.UtcNow.AddHours(7)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in AI chat endpoint");
                return StatusCode(500, new { message = "Lỗi khi xử lý yêu cầu chat" });
            }
        }

        /// <summary>
        /// Generate quiz questions from lesson content
        /// </summary>
        /// <param name="request">Request with lesson content and number of questions</param>
        /// <returns>Generated quiz questions in JSON format</returns>
        [HttpPost("generate-quiz")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<ActionResult<QuizGenerationResponse>> GenerateQuiz([FromBody] QuizGenerationRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.LessonContent))
                {
                    return BadRequest(new { message = "Nội dung bài học không được để trống" });
                }

                var questionsJson = await _aiService.GenerateQuizQuestionsAsync(
                    request.LessonContent,
                    request.NumberOfQuestions ?? 5
                );

                return Ok(new QuizGenerationResponse
                {
                    QuestionsJson = questionsJson,
                    Timestamp = DateTime.UtcNow.AddHours(7)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating quiz questions");
                return StatusCode(500, new { message = "Lỗi khi tạo câu hỏi quiz" });
            }
        }

        /// <summary>
        /// Generate quiz questions from course in database (reads all lessons and sublessons)
        /// </summary>
        /// <param name="request">Request with courseId and number of questions</param>
        /// <returns>Generated quiz questions in JSON format</returns>
        [HttpPost("generate-quiz-from-course")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<ActionResult<QuizGenerationResponse>> GenerateQuizFromCourse([FromBody] QuizGenerationFromCourseRequest request)
        {
            try
            {
                if (request.CourseId <= 0)
                {
                    return BadRequest(new { message = "CourseId không hợp lệ" });
                }

                var questionsJson = await _aiService.GenerateQuizFromCourseIdAsync(
                    request.CourseId,
                    request.NumberOfQuestions ?? 5
                );

                return Ok(new QuizGenerationResponse
                {
                    QuestionsJson = questionsJson,
                    Timestamp = DateTime.UtcNow.AddHours(7)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating quiz from course {CourseId}", request.CourseId);
                return StatusCode(500, new { message = "Lỗi khi tạo câu hỏi quiz từ khóa học" });
            }
        }

        /// <summary>
        /// Summarize lesson content
        /// </summary>
        /// <param name="request">Request with content to summarize</param>
        /// <returns>Summary of the content</returns>
        [HttpPost("summarize")]
        [Authorize]
        public async Task<ActionResult<SummarizeResponse>> Summarize([FromBody] SummarizeRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.Content))
                {
                    return BadRequest(new { message = "Nội dung không được để trống" });
                }

                var summary = await _aiService.SummarizeContentAsync(request.Content);

                return Ok(new SummarizeResponse
                {
                    Summary = summary,
                    Timestamp = DateTime.UtcNow.AddHours(7)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error summarizing content");
                return StatusCode(500, new { message = "Lỗi khi tóm tắt nội dung" });
            }
        }

        /// <summary>
        /// Analyze feedback and provide insights
        /// </summary>
        /// <param name="request">Request with feedback text</param>
        /// <returns>Analysis and suggestions</returns>
        [HttpPost("analyze-feedback")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<FeedbackAnalysisResponse>> AnalyzeFeedback([FromBody] FeedbackAnalysisRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.FeedbackText))
                {
                    return BadRequest(new { message = "Nội dung phản hồi không được để trống" });
                }

                var analysis = await _aiService.AnalyzeFeedbackAsync(request.FeedbackText);

                return Ok(new FeedbackAnalysisResponse
                {
                    Analysis = analysis,
                    Timestamp = DateTime.UtcNow.AddHours(7)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error analyzing feedback");
                return StatusCode(500, new { message = "Lỗi khi phân tích phản hồi" });
            }
        }
    }

    // DTOs
    public class ChatRequest
    {
        public string Message { get; set; } = string.Empty;
        public List<ChatMessage>? ConversationHistory { get; set; }
        public string? Context { get; set; }
    }

    public class ChatResponse
    {
        public string Response { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }

    public class QuizGenerationRequest
    {
        public string LessonContent { get; set; } = string.Empty;
        public int? NumberOfQuestions { get; set; } = 5;
    }

    public class QuizGenerationFromCourseRequest
    {
        public int CourseId { get; set; }
        public int? NumberOfQuestions { get; set; } = 5;
    }

    public class QuizGenerationResponse
    {
        public string QuestionsJson { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }

    public class SummarizeRequest
    {
        public string Content { get; set; } = string.Empty;
    }

    public class SummarizeResponse
    {
        public string Summary { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }

    public class FeedbackAnalysisRequest
    {
        public string FeedbackText { get; set; } = string.Empty;
    }

    public class FeedbackAnalysisResponse
    {
        public string Analysis { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }
}

