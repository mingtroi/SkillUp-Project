using SkillUp.Domain.Enums;

namespace SkillUp.Application.DTOs
{
    // Quiz DTOs
    public class QuizDto
    {
        public int QuizId { get; set; }
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public decimal PassScore { get; set; }
        public int AttemptLimit { get; set; }
        public int? TimeLimit { get; set; } // Time limit in minutes, null = no limit
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public List<QuestionDto> Questions { get; set; } = new List<QuestionDto>();
        
        /// <summary>
        /// User đã hoàn thành quiz hay chưa (đã submit attempt)
        /// </summary>
        public bool IsCompleted { get; set; } = false;
        
        /// <summary>
        /// Điểm cao nhất của user (0-100), null nếu chưa làm
        /// </summary>
        public decimal? UserScore { get; set; }
        
        /// <summary>
        /// Số lần user đã làm quiz (chỉ tính attempts đã submit)
        /// </summary>
        public int UserAttemptCount { get; set; } = 0;
        
        /// <summary>
        /// Số lần còn lại có thể làm quiz (AttemptLimit - UserAttemptCount)
        /// </summary>
        public int RemainingAttempts { get; set; } = 0;
    }

    public class CreateQuizDto
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal PassScore { get; set; } = 70;
        public int AttemptLimit { get; set; } = 3;
        public int? TimeLimit { get; set; } // Time limit in minutes, null = no limit
        /// <summary>
        /// Optional: Tạo quiz cùng với questions trong 1 request
        /// </summary>
        public List<CreateQuestionDto>? Questions { get; set; }
    }
    
    /// <summary>
    /// Batch create questions cho quiz đã tồn tại
    /// </summary>
    public class BatchCreateQuestionsDto
    {
        public List<CreateQuestionDto> Questions { get; set; } = new List<CreateQuestionDto>();
    }

    /// <summary>
    /// Sync all questions in one API call (create + update + delete)
    /// </summary>
    public class SyncQuestionsDto
    {
        public List<int> QuestionsToDelete { get; set; } = new List<int>();
        public List<CreateQuestionDto> QuestionsToCreate { get; set; } = new List<CreateQuestionDto>();
        public List<UpdateQuestionWithIdDto> QuestionsToUpdate { get; set; } = new List<UpdateQuestionWithIdDto>();
    }

    /// <summary>
    /// Update question with ID
    /// </summary>
    public class UpdateQuestionWithIdDto
    {
        public int QuestionId { get; set; }
        public string? Title { get; set; }
        public string? QuestionType { get; set; }
        public decimal? Points { get; set; }
        public int? OrderIndex { get; set; }
        public List<UpdateAnswerOptionDto>? AnswerOptions { get; set; }
    }

    public class UpdateQuizDto
    {
        public string? Title { get; set; }
        public decimal? PassScore { get; set; }
        public int? AttemptLimit { get; set; }
        public int? TimeLimit { get; set; } // Time limit in minutes, null = no limit
    }

    // Question DTOs
    public class QuestionDto
    {
        public int QuestionId { get; set; }
        public int QuizId { get; set; }
        public string Title { get; set; } = string.Empty;
        public QuestionType QuestionType { get; set; } = QuestionType.SingleChoice;
        public decimal Points { get; set; }
        public int OrderIndex { get; set; }
        public List<AnswerOptionDto> AnswerOptions { get; set; } = new List<AnswerOptionDto>();
    }

    public class CreateQuestionDto
    {
        public int QuizId { get; set; }
        public string Title { get; set; } = string.Empty;
        public QuestionType QuestionType { get; set; } = QuestionType.SingleChoice;
        public decimal Points { get; set; } = 1;
        public int OrderIndex { get; set; }
        public List<CreateAnswerOptionDto> AnswerOptions { get; set; } = new List<CreateAnswerOptionDto>();
    }

    public class UpdateQuestionDto
    {
        public string? Title { get; set; }
        public QuestionType? QuestionType { get; set; }
        public decimal? Points { get; set; }
        public int? OrderIndex { get; set; }
        public List<UpdateAnswerOptionDto>? AnswerOptions { get; set; }
    }

    // Answer Option DTOs
    public class AnswerOptionDto
    {
        public int OptionId { get; set; }
        public int QuestionId { get; set; }
        public string Content { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
    }

    public class CreateAnswerOptionDto
    {
        public string Content { get; set; } = string.Empty;
        public bool IsCorrect { get; set; } = false;
    }

    public class UpdateAnswerOptionDto
    {
        public int OptionId { get; set; }
        public string? Content { get; set; }
        public bool? IsCorrect { get; set; }
    }

    // Quiz Attempt DTOs
    public class QuizAttemptDto
    {
        public int AttemptId { get; set; }
        public int QuizId { get; set; }
        public string QuizTitle { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public DateTime StartedAt { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public decimal? Score { get; set; }
        public bool? Passed { get; set; }
        public List<QuizAttemptAnswerDto> Answers { get; set; } = new List<QuizAttemptAnswerDto>();
    }

    public class StartQuizAttemptDto
    {
        public int QuizId { get; set; }
    }

    public class SubmitQuizAttemptDto
    {
        public int AttemptId { get; set; }
        public List<QuizAnswerDto> Answers { get; set; } = new List<QuizAnswerDto>();
    }

    public class QuizAnswerDto
    {
        public int QuestionId { get; set; }
        public int? SelectedOptionId { get; set; }
        public string? AnswerText { get; set; }
    }

    public class QuizAttemptAnswerDto
    {
        public int AttemptAnswerId { get; set; }
        public int AttemptId { get; set; }
        public int QuestionId { get; set; }
        public string QuestionTitle { get; set; } = string.Empty;
        public int? SelectedOptionId { get; set; }
        public string? SelectedOptionContent { get; set; }
        public string? AnswerText { get; set; }
        public bool? IsCorrect { get; set; }
    }

    // Quiz Summary DTOs
    public class QuizSummaryDto
    {
        public int QuizId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public decimal PassScore { get; set; }
        public int AttemptLimit { get; set; }
        public int? TimeLimit { get; set; } // Time limit in minutes, null = no limit
        public int QuestionCount { get; set; }
        public decimal TotalPoints { get; set; }          
        public decimal? UserBestScore { get; set; }
        public int UserAttemptCount { get; set; }
        public bool? UserPassed { get; set; }
        public bool CanAttempt { get; set; }
    }
}
