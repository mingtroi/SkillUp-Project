using SkillUp.Application.DTOs;

namespace SkillUp.Application.Services
{
    public interface IQuizService
    {
        // Quiz CRUD
        Task<PagedResult<QuizDto>> GetQuizzesAsync(int page = 1, int pageSize = 10, string? search = null);
        Task<QuizDto?> GetQuizByIdAsync(int quizId);
        Task<QuizDto?> GetQuizByCourseIdAsync(int courseId);
        Task<QuizDto?> CreateQuizAsync(CreateQuizDto createQuizDto, int createdBy);
        Task<QuizDto?> UpdateQuizAsync(int quizId, UpdateQuizDto updateQuizDto);
        Task<bool> DeleteQuizAsync(int quizId);
        Task<bool> RestoreQuizAsync(int quizId);

        // Question CRUD
        Task<List<QuestionDto>> GetQuestionsByQuizIdAsync(int quizId);
        Task<QuestionDto?> GetQuestionByIdAsync(int questionId);
        Task<QuestionDto?> CreateQuestionAsync(CreateQuestionDto createQuestionDto);
        Task<List<QuestionDto>> BatchCreateQuestionsAsync(int quizId, List<CreateQuestionDto> questions);
        Task<QuestionDto?> UpdateQuestionAsync(int questionId, UpdateQuestionDto updateQuestionDto);
        Task<bool> DeleteQuestionAsync(int questionId);
        Task<List<QuestionDto>> SyncQuestionsAsync(int quizId, SyncQuestionsDto syncDto);

        // Answer Option CRUD
        Task<List<AnswerOptionDto>> GetAnswerOptionsByQuestionIdAsync(int questionId);
        Task<AnswerOptionDto?> CreateAnswerOptionAsync(int questionId, CreateAnswerOptionDto createAnswerOptionDto);
        Task<AnswerOptionDto?> UpdateAnswerOptionAsync(int optionId, UpdateAnswerOptionDto updateAnswerOptionDto);
        Task<bool> DeleteAnswerOptionAsync(int optionId);

        // Quiz Attempts
        Task<QuizAttemptDto?> StartQuizAttemptAsync(int quizId, int userId);
        Task<QuizAttemptDto?> SubmitQuizAttemptAsync(int attemptId, SubmitQuizAttemptDto submitDto, int userId);
        Task<List<QuizAttemptDto>> GetUserQuizAttemptsAsync(int userId, int? quizId = null);
        Task<QuizAttemptDto?> GetQuizAttemptByIdAsync(int attemptId, int userId);
        Task<QuizSummaryDto?> GetQuizSummaryAsync(int quizId, int userId);
    }
}
