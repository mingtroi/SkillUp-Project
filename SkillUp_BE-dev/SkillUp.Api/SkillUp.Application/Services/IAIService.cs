namespace SkillUp.Application.Services
{
    /// <summary>
    /// AI Service interface for chatbot and AI-powered features
    /// </summary>
    public interface IAIService
    {
        /// <summary>
        /// Chat with AI chatbot
        /// </summary>
        /// <param name="message">User message</param>
        /// <param name="conversationHistory">Previous conversation messages (optional)</param>
        /// <param name="context">Additional context about SkillUp system (optional)</param>
        /// <returns>AI response</returns>
        Task<string> ChatAsync(string message, List<ChatMessage>? conversationHistory = null, string? context = null);

        /// <summary>
        /// Generate quiz questions from lesson content
        /// </summary>
        /// <param name="lessonContent">Content of the lesson</param>
        /// <param name="numberOfQuestions">Number of questions to generate</param>
        /// <returns>Generated quiz questions in JSON format</returns>
        Task<string> GenerateQuizQuestionsAsync(string lessonContent, int numberOfQuestions = 5);

        /// <summary>
        /// Generate quiz questions from course in database (reads all lessons and sublessons)
        /// </summary>
        /// <param name="courseId">ID of the course to generate quiz from</param>
        /// <param name="numberOfQuestions">Number of questions to generate</param>
        /// <returns>Generated quiz questions in JSON format</returns>
        Task<string> GenerateQuizFromCourseIdAsync(int courseId, int numberOfQuestions = 5);

        /// <summary>
        /// Summarize lesson content
        /// </summary>
        /// <param name="content">Lesson content to summarize</param>
        /// <returns>Summary of the content</returns>
        Task<string> SummarizeContentAsync(string content);

        /// <summary>
        /// Analyze feedback and provide insights
        /// </summary>
        /// <param name="feedbackText">Feedback text to analyze</param>
        /// <returns>Analysis and suggestions</returns>
        Task<string> AnalyzeFeedbackAsync(string feedbackText);
    }

    /// <summary>
    /// Chat message model for conversation history
    /// </summary>
    public class ChatMessage
    {
        public string Role { get; set; } = string.Empty; // "user" or "assistant"
        public string Content { get; set; } = string.Empty;
    }
}

