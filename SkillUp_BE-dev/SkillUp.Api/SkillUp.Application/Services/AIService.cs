using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text;
using System.Text.Json;
using SkillUp.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using SkillUp.Domain.Entities;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;

namespace SkillUp.Application.Services
{
    /// <summary>
    /// AI Service implementation - Now using OpenRouter (supports Gemini, GPT-4, Claude, etc.)
    /// Old Gemini code is commented for easy rollback
    /// </summary>
    public class AIService : IAIService
    {
        // OpenRouter options (active)
        private readonly OpenRouterOptions _openRouterOptions;
        
        // Gemini options (kept for rollback - commented out in usage)
        // private readonly GeminiOptions _geminiOptions;
        
        private readonly ILogger<AIService> _logger;
        private readonly HttpClient _httpClient;
        private readonly ISystemSettingService _systemSettingService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMemoryCache _cache;
        private const int DEBOUNCE_SECONDS = 3; // Chặn duplicate requests trong 3 giây
        private const int CACHE_MINUTES = 60; // Cache response 1 giờ

        public AIService(
            IOptions<OpenRouterOptions> openRouterOptions,
            // IOptions<GeminiOptions> geminiOptions, // Commented for rollback
            ILogger<AIService> logger, 
            HttpClient httpClient, 
            ISystemSettingService systemSettingService, 
            IUnitOfWork unitOfWork, 
            IMemoryCache cache)
        {
            _openRouterOptions = openRouterOptions.Value;
            // _geminiOptions = geminiOptions.Value; // Commented for rollback
            _logger = logger;
            _httpClient = httpClient;
            _systemSettingService = systemSettingService;
            _unitOfWork = unitOfWork;
            _cache = cache;

            _logger.LogInformation("AI Service initialized (OpenRouter)");
        }

        /// <summary>
        /// Get API key from database (priority) or appsettings (fallback)
        /// Uses SystemSettingService with 1-hour cache
        /// </summary>
        private async Task<string> GetApiKeyAsync()
        {
            try
            {
                // Try to get API key from database first (cached by SystemSettingService)
                var dbApiKey = await _systemSettingService.GetAiApiKeyValueAsync();

                if (!string.IsNullOrEmpty(dbApiKey))
                {
                    // Log masked API key for debugging (first 10 chars + last 4 chars)
                    var maskedKey = dbApiKey.Length > 14 
                        ? $"{dbApiKey.Substring(0, 10)}...{dbApiKey.Substring(dbApiKey.Length - 4)}" 
                        : "***";
                    _logger.LogInformation("Using AI API key from database (cached) - Key: {MaskedKey}", maskedKey);
                    return dbApiKey;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to get API key from database, falling back to appsettings");
            }

            // Fallback to appsettings (OpenRouter)
            if (!string.IsNullOrEmpty(_openRouterOptions.ApiKey))
            {
                _logger.LogInformation("Using AI API key from appsettings (OpenRouter)");
                return _openRouterOptions.ApiKey;
            }

            throw new InvalidOperationException(
                "OpenRouter API Key is missing. " +
                "Please configure it via Admin Settings UI or add 'OpenRouter:ApiKey' to appsettings.json. " +
                "Get your API key from: https://openrouter.ai/keys");
        }

        /// <summary>
        /// Get model name from database or appsettings
        /// Note: Model name is rarely changed, so no caching needed
        /// </summary>
        private async Task<string> GetModelNameAsync()
        {
            try
            {
                var dbModel = await _systemSettingService.GetSettingValueAsync(SystemSettingKeys.AI_MODEL);

                if (!string.IsNullOrEmpty(dbModel))
                    return dbModel;
            }
            catch
            {
                // Ignore error, use appsettings value
            }

            // OpenRouter model format: google/gemini-2.0-flash-exp:free
            return _openRouterOptions.ModelName ?? "google/gemini-2.0-flash-exp:free";
        }

        // ========== GEMINI CODE (COMMENTED FOR ROLLBACK) ==========
        /*
        /// <summary>
        /// Build API URL dynamically with current API key (Gemini)
        /// </summary>
        private async Task<string> GetApiUrlAsync()
        {
            var apiKey = await GetApiKeyAsync();
            var modelName = await GetModelNameAsync();
            return $"https://generativelanguage.googleapis.com/v1beta/models/{modelName}:generateContent?key={apiKey}";
        }
        */

        public async Task<string> ChatAsync(string message, List<ChatMessage>? conversationHistory = null, string? context = null)
        {
            try
            {
                // Tạo cache key từ message (không bao gồm history để cache đơn giản hơn)
                var messageHash = ComputeHash(message);
                var cacheKey = $"ai_chat_{messageHash}";
                var debounceKey = $"ai_debounce_{messageHash}";

                // Check debouncing: chặn duplicate requests trong 3 giây
                if (_cache.TryGetValue(debounceKey, out var lastRequestTime))
                {
                    var timeSinceLastRequest = DateTime.UtcNow - (DateTime)lastRequestTime;
                    if (timeSinceLastRequest.TotalSeconds < DEBOUNCE_SECONDS)
                    {
                        _logger.LogWarning("AI chat: Duplicate request blocked (debouncing). Message hash: {Hash}, Time since last: {Seconds}s", 
                            messageHash, timeSinceLastRequest.TotalSeconds);
                        return "Vui lòng đợi vài giây trước khi gửi lại câu hỏi.";
                    }
                }

                // Set debounce key (expire sau 3 giây)
                _cache.Set(debounceKey, DateTime.UtcNow, TimeSpan.FromSeconds(DEBOUNCE_SECONDS));

                // Check cache: nếu có response cached → trả về luôn
                if (_cache.TryGetValue(cacheKey, out string? cachedResponse) && !string.IsNullOrEmpty(cachedResponse))
                {
                    _logger.LogInformation("AI chat: Returning cached response. Message hash: {Hash}", messageHash);
                    return cachedResponse;
                }

                // Build system prompt with SkillUp context
                var systemPrompt = BuildSystemPrompt(context);

                // Build conversation history
                var chatHistory = new List<string>();
                
                if (conversationHistory != null && conversationHistory.Any())
                {
                    foreach (var msg in conversationHistory)
                    {
                        chatHistory.Add($"{msg.Role}: {msg.Content}");
                    }
                }

                // Combine system prompt, history, and current message
                var fullPrompt = systemPrompt;
                if (chatHistory.Any())
                {
                    fullPrompt += "\n\nPrevious conversation:\n" + string.Join("\n", chatHistory);
                }
                fullPrompt += $"\n\nUser: {message}\nAssistant:";

                // Generate response (using OpenRouter)
                var responseText = await CallOpenRouterApiAsync(fullPrompt);

                // Search for relevant courses based on user message
                var relevantCourses = await SearchRelevantCoursesAsync(message);

                // Append course recommendations if found
                if (relevantCourses.Any())
                {
                    responseText += "\n\n📚 **Khóa học liên quan:**";
                    foreach (var course in relevantCourses)
                    {
                        responseText += $"\n• {course.Name}";
                    }
                }

                // Cache response (1 giờ)
                _cache.Set(cacheKey, responseText, TimeSpan.FromMinutes(CACHE_MINUTES));

                _logger.LogInformation("AI chat response generated successfully");
                return responseText;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating AI chat response");
                return "Xin lỗi, đã xảy ra lỗi khi xử lý yêu cầu của bạn. Vui lòng thử lại sau.";
            }
        }

        /// <summary>
        /// Compute hash for message (for cache key)
        /// </summary>
        private string ComputeHash(string input)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(input);
                var hash = sha256.ComputeHash(bytes);
                return Convert.ToBase64String(hash).Substring(0, 16); // Lấy 16 ký tự đầu
            }
        }

        /// <summary>
        /// Search for relevant courses based on keywords from user message
        /// Only triggered when user explicitly asks for courses with pattern: "cho tôi khóa học [keyword]"
        /// </summary>
        private async Task<List<Course>> SearchRelevantCoursesAsync(string message)
        {
            try
            {
                var messageLower = message.ToLower().Trim();

                // Only search if user explicitly asks for courses
                if (!messageLower.StartsWith("cho tôi khóa học") &&
                    !messageLower.StartsWith("cho tôi khoá học") &&
                    !messageLower.Contains("cho tôi khóa học") &&
                    !messageLower.Contains("cho tôi khoá học"))
                {
                    return new List<Course>();
                }

                // Extract keyword after "cho tôi khóa học"
                var keyword = messageLower
                    .Replace("cho tôi khóa học", "")
                    .Replace("cho tôi khoá học", "")
                    .Trim();

                if (string.IsNullOrWhiteSpace(keyword))
                    return new List<Course>();

                // Search courses by Name or Description containing keyword
                // Only return Approved courses
                var courses = await _unitOfWork.Courses.GetQueryable()
                    .Where(c => c.Status == "Approved" &&
                        (EF.Functions.Like(c.Name, $"%{keyword}%") ||
                         EF.Functions.Like(c.Description ?? "", $"%{keyword}%")))
                    .OrderByDescending(c => c.CreatedAt)
                    .Take(3)
                    .ToListAsync();

                return courses;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching relevant courses");
                return new List<Course>();
            }
        }

        public async Task<string> GenerateQuizQuestionsAsync(string lessonContent, int numberOfQuestions = 5)
        {
            try
            {
                // Optimized prompt - shorter, clearer instructions
                var prompt = $@"Tạo {numberOfQuestions} câu hỏi trắc nghiệm từ nội dung sau. Mỗi câu có 4 đáp án, chỉ 1 đáp án đúng. Trả về JSON:

{{
  ""questions"": [
    {{
      ""question"": ""Câu hỏi"",
      ""options"": [""Đáp án 1"", ""Đáp án 2"", ""Đáp án 3"", ""Đáp án 4""],
      ""correctAnswer"": 0,
      ""explanation"": ""Giải thích""
    }}
  ]
}}

Nội dung:
{lessonContent}

Lưu ý: Chỉ trả về JSON, không có markdown blocks.";

                var responseText = await CallOpenRouterApiAsync(prompt);

                // Clean markdown code blocks if Gemini includes them
                var cleanedResponse = CleanMarkdownCodeBlocks(responseText);

                return cleanedResponse;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating quiz questions");
                return "{}";
            }
        }

        public async Task<string> GenerateQuizFromCourseIdAsync(int courseId, int numberOfQuestions = 5)
        {
            try
            {
                // Lấy course từ database với tất cả Lessons và SubLessons
                var course = await _unitOfWork.Courses.GetQueryable()
                    .Include(c => c.Lessons.Where(l => !l.IsDeleted).OrderBy(l => l.OrderIndex))
                        .ThenInclude(l => l.SubLessons.Where(sl => !sl.IsDeleted).OrderBy(sl => sl.OrderIndex))
                    .FirstOrDefaultAsync(c => c.CourseId == courseId && !c.IsDeleted);

                if (course == null)
                {
                    _logger.LogWarning("Course with ID {CourseId} not found", courseId);
                    return JsonSerializer.Serialize(new
                    {
                        error = "Không tìm thấy khóa học",
                        message = $"Khóa học với ID {courseId} không tồn tại hoặc đã bị xóa"
                    });
                }

                // Optimized content building - limit to essential info, truncate long descriptions
                var contentBuilder = new StringBuilder();
                contentBuilder.Append($"Khóa học: {course.Name}");
                
                if (!string.IsNullOrWhiteSpace(course.Description))
                {
                    var desc = course.Description.Length > 200 
                        ? course.Description.Substring(0, 200) + "..." 
                        : course.Description;
                    contentBuilder.Append($"\nMô tả: {desc}");
                }

                // Limit to first 7 lessons to reduce token usage
                var lessons = course.Lessons?.OrderBy(l => l.OrderIndex).Take(7).ToList() ?? new List<Lesson>();
                
                if (lessons.Any())
                {
                    contentBuilder.Append($"\n\nNội dung ({lessons.Count} bài):");
                    
                    foreach (var lesson in lessons)
                    {
                        contentBuilder.Append($"\n\nBài {lesson.OrderIndex}: {lesson.Title}");
                        
                        if (!string.IsNullOrWhiteSpace(lesson.Description))
                        {
                            var lessonDesc = lesson.Description.Length > 150 
                                ? lesson.Description.Substring(0, 150) + "..." 
                                : lesson.Description;
                            contentBuilder.Append($"\n{lessonDesc}");
                        }

                        // Limit to first 3 sublessons per lesson
                        var subLessons = lesson.SubLessons?.OrderBy(sl => sl.OrderIndex).Take(3).ToList() ?? new List<SubLesson>();
                        if (subLessons.Any())
                        {
                            foreach (var subLesson in subLessons)
                            {
                                contentBuilder.Append($"\n- {subLesson.Title}");
                            }
                        }
                    }
                }

                var courseContent = contentBuilder.ToString();
                
                // Log content length for monitoring
                _logger.LogInformation("Course {CourseId} content length: {Length} chars", courseId, courseContent.Length);

                // Optimized prompt - shorter, clearer
                var prompt = $@"Tạo {numberOfQuestions} câu hỏi trắc nghiệm từ khóa học sau. Câu hỏi bao quát toàn bộ nội dung, độ khó từ dễ đến khó. Mỗi câu 4 đáp án, chỉ 1 đúng. Trả về JSON:

{{
  ""questions"": [
    {{
      ""question"": ""Câu hỏi"",
      ""options"": [""Đáp án 1"", ""Đáp án 2"", ""Đáp án 3"", ""Đáp án 4""],
      ""correctAnswer"": 0,
      ""explanation"": ""Giải thích""
    }}
  ]
}}

Nội dung khóa học:
{courseContent}

Lưu ý: Chỉ trả về JSON, không có markdown blocks.";

                var responseText = await CallOpenRouterApiAsync(prompt);

                // Clean markdown code blocks if Gemini includes them
                var cleanedResponse = CleanMarkdownCodeBlocks(responseText);

                return cleanedResponse;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating quiz from course {CourseId}", courseId);
                return JsonSerializer.Serialize(new
                {
                    error = "Lỗi khi tạo quiz",
                    message = ex.Message
                });
            }
        }

        public async Task<string> SummarizeContentAsync(string content)
        {
            try
            {
                // Optimized prompt - shorter
                var prompt = $"Tóm tắt ngắn gọn, tập trung điểm chính:\n\n{content}";

                var responseText = await CallOpenRouterApiAsync(prompt);
                return responseText;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error summarizing content");
                return "Không thể tóm tắt nội dung này.";
            }
        }

        public async Task<string> AnalyzeFeedbackAsync(string feedbackText)
        {
            try
            {
                // Optimized prompt - shorter, clearer structure
                var prompt = $"Phân tích phản hồi và đưa ra:\n1. Điểm tích cực\n2. Điểm cần cải thiện\n3. Gợi ý cụ thể\n\nPhản hồi: {feedbackText}";

                var responseText = await CallOpenRouterApiAsync(prompt);
                return responseText;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error analyzing feedback");
                return "Không thể phân tích phản hồi này.";
            }
        }

        // ========== OPENROUTER API CALL (ACTIVE) ==========
        private async Task<string> CallOpenRouterApiAsync(string prompt)
        {
            try
            {
                var apiKey = await GetApiKeyAsync();
                var model = await GetModelNameAsync();
                
                // Log prompt length for token monitoring
                var promptLength = prompt.Length;
                var estimatedTokens = promptLength / 4;
                _logger.LogInformation("OpenRouter API call - Prompt length: {Length} chars, Estimated tokens: ~{Tokens}", 
                    promptLength, estimatedTokens);
                
                // Log masked API key
                var maskedKey = apiKey.Length > 14 
                    ? $"{apiKey.Substring(0, 10)}...{apiKey.Substring(apiKey.Length - 4)}" 
                    : "***";
                _logger.LogInformation("Calling OpenRouter API - Model: {Model}, API Key: {MaskedKey}", model, maskedKey);

                // Set headers
                _httpClient.DefaultRequestHeaders.Clear();
                _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
                _httpClient.DefaultRequestHeaders.Add("HTTP-Referer", "https://skillup.id.vn");
                _httpClient.DefaultRequestHeaders.Add("X-Title", "SkillUp LMS");

                // OpenRouter uses OpenAI-compatible format
                var requestBody = new
                {
                    model = model,
                    messages = new[]
                    {
                        new { role = "user", content = prompt }
                    },
                    temperature = _openRouterOptions.Temperature,
                    max_tokens = _openRouterOptions.MaxTokens
                };

                var json = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync("https://openrouter.ai/api/v1/chat/completions", content);
                var responseJson = await response.Content.ReadAsStringAsync();
                
                _logger.LogInformation("OpenRouter API response status: {StatusCode}", response.StatusCode);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("OpenRouter API error: {StatusCode} - {ResponseBody}", response.StatusCode, responseJson);
                    return $"Lỗi API: {response.StatusCode} - {responseJson}";
                }

                // Parse OpenAI-compatible response
                var responseObj = JsonSerializer.Deserialize<JsonElement>(responseJson);

                if (responseObj.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
                {
                    var choice = choices[0];
                    if (choice.TryGetProperty("message", out var message) &&
                        message.TryGetProperty("content", out var contentProp))
                    {
                        var responseText = contentProp.GetString();
                        _logger.LogInformation("Successfully got response from OpenRouter API");
                        return responseText ?? "Xin lỗi, tôi không thể tạo phản hồi lúc này.";
                    }
                }

                _logger.LogWarning("Unexpected response structure from OpenRouter API: {ResponseBody}", responseJson);
                return "Xin lỗi, tôi không thể tạo phản hồi lúc này.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling OpenRouter API. Message: {Message}", ex.Message);
                return $"Lỗi: {ex.Message}";
            }
        }

        // ========== GEMINI CODE (COMMENTED FOR ROLLBACK) ==========
        /*
        private async Task<string> CallGeminiApiAsync(string prompt)
        {
            try
            {
                // Get API URL dynamically (with latest API key from database)
                var apiUrl = await GetApiUrlAsync();
                var apiKey = await GetApiKeyAsync();
                
                // Log prompt length for token monitoring
                var promptLength = prompt.Length;
                var estimatedTokens = promptLength / 4; // Rough estimate: ~4 chars per token
                _logger.LogInformation("Gemini API call - Prompt length: {Length} chars, Estimated tokens: ~{Tokens}", 
                    promptLength, estimatedTokens);
                
                // Log masked API key for debugging (first 10 chars + last 4 chars)
                var maskedKey = apiKey.Length > 14 
                    ? $"{apiKey.Substring(0, 10)}...{apiKey.Substring(apiKey.Length - 4)}" 
                    : "***";
                _logger.LogInformation("Calling Gemini API - Model: {Model}, API Key: {MaskedKey}", 
                    await GetModelNameAsync(), maskedKey);

                var requestBody = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = new[] { new { text = prompt } }
                        }
                    },
                    generationConfig = new
                    {
                        temperature = _geminiOptions.Temperature,
                        maxOutputTokens = _geminiOptions.MaxOutputTokens
                    }
                };

                var json = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                _logger.LogInformation("Request body: {RequestBody}", json);

                var response = await _httpClient.PostAsync(apiUrl, content);
                
                var responseJson = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("Gemini API response status: {StatusCode}", response.StatusCode);
                _logger.LogInformation("Gemini API response body: {ResponseBody}", responseJson);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Gemini API error: {StatusCode} - {ResponseBody}", response.StatusCode, responseJson);
                    
                    // Parse error để hiển thị message thân thiện hơn
                    if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                    {
                        try
                        {
                            var errorObj = JsonSerializer.Deserialize<JsonElement>(responseJson);
                            if (errorObj.TryGetProperty("error", out var error))
                            {
                                if (error.TryGetProperty("message", out var message))
                                {
                                    var errorMessage = message.GetString();
                                    if (errorMessage != null && errorMessage.Contains("limit: 0"))
                                    {
                                        return "API key chưa có quota. Vui lòng:\n" +
                                               "1. Enable billing cho project trong Google Cloud Console\n" +
                                               "2. Hoặc đợi vài phút để quota được kích hoạt\n" +
                                               "3. Hoặc tạo API key mới từ Google AI Studio: https://aistudio.google.com/app/apikey";
                                    }
                                }
                            }
                        }
                        catch { }
                        
                        return "Đã vượt quá giới hạn quota. Vui lòng thử lại sau vài phút hoặc kiểm tra billing account.";
                    }
                    
                    return $"Lỗi API: {response.StatusCode} - {responseJson}";
                }

                var responseObj = JsonSerializer.Deserialize<JsonElement>(responseJson);

                // Extract text from response
                if (responseObj.TryGetProperty("candidates", out var candidates) &&
                    candidates.GetArrayLength() > 0)
                {
                    var candidate = candidates[0];
                    if (candidate.TryGetProperty("content", out var contentObj) &&
                        contentObj.TryGetProperty("parts", out var parts) &&
                        parts.GetArrayLength() > 0)
                    {
                        var part = parts[0];
                        if (part.TryGetProperty("text", out var text))
                        {
                            _logger.LogInformation("Successfully got response from Gemini API");
                            return text.GetString() ?? "Xin lỗi, tôi không thể tạo phản hồi lúc này.";
                        }
                    }
                }

                _logger.LogWarning("Unexpected response structure from Gemini API: {ResponseBody}", responseJson);
                return "Xin lỗi, tôi không thể tạo phản hồi lúc này.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Gemini API. Message: {Message}", ex.Message);
                return $"Lỗi: {ex.Message}";
            }
        }
        */

        /// <summary>
        /// Clean markdown code blocks from AI response
        /// Removes ```json and ``` wrappers if present
        /// </summary>
        private string CleanMarkdownCodeBlocks(string response)
        {
            if (string.IsNullOrWhiteSpace(response))
                return response;

            // Remove markdown code block syntax
            var cleaned = response.Trim();

            // Remove starting ```json or ```
            if (cleaned.StartsWith("```json"))
                cleaned = cleaned.Substring(7).TrimStart();
            else if (cleaned.StartsWith("```"))
                cleaned = cleaned.Substring(3).TrimStart();

            // Remove ending ```
            if (cleaned.EndsWith("```"))
                cleaned = cleaned.Substring(0, cleaned.Length - 3).TrimEnd();

            return cleaned.Trim();
        }

        /// <summary>
        /// Build system prompt with SkillUp context (optimized for token efficiency)
        /// </summary>
        private string BuildSystemPrompt(string? additionalContext = null)
        {
            var basePrompt = "Bạn là trợ lý AI của SkillUp - nền tảng đào tạo nhân sự (https://skillup.id.vn/). Trả lời ngắn gọn (2-3 câu) về học tập và lộ trình. " +
                             "QUY TẮC QUAN TRỌNG: " +
                             "1. KHÔNG ĐƯỢC liệt kê tên khóa học cụ thể, không bịa thông tin về khóa học. Chỉ đưa gợi ý chung về cách học và kiến thức cần có. " +
                             "2. KHÔNG ĐƯỢC tự tạo link/URL. Nếu cần đề cập link, chỉ dùng: https://skillup.id.vn/ " +
                             "3. Nếu user hỏi về khóa học, hãy đề nghị họ viết: 'cho tôi khóa học [tên]' để xem danh sách khóa học có sẵn.";

            if (!string.IsNullOrEmpty(additionalContext))
            {
                basePrompt += $"\n\nContext: {additionalContext}";
            }

            return basePrompt;
        }
    }
}

