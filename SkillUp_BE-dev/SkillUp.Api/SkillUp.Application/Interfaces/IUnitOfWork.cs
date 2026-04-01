using SkillUp.Domain.Entities;

namespace SkillUp.Application.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IRepository<User> Users { get; }
        IRepository<Role> Roles { get; }
        IRepository<UserRole> UserRoles { get; }
        IRepository<Course> Courses { get; }
        IRepository<Lesson> Lessons { get; }
        IRepository<LearningPath> LearningPaths { get; }
        IRepository<LearningPathItem> LearningPathItems { get; }
        IRepository<Enrollment> Enrollments { get; }
        IRepository<Quiz> Quizzes { get; }
        IRepository<Question> Questions { get; }
        IRepository<AnswerOption> AnswerOptions { get; }
        IRepository<QuizAttempt> QuizAttempts { get; }
        IRepository<QuizAttemptAnswer> QuizAttemptAnswers { get; }
        IRepository<Feedback> Feedbacks { get; }
        IRepository<Comment> Comments { get; }
        IRepository<LearningProgress> LearningProgresses { get; }
        IRepository<LessonProgress> LessonProgresses { get; }
        IRepository<SubLessonProgress> SubLessonProgresses { get; }
        IRepository<RefreshToken> RefreshTokens { get; }
        IRepository<SkillUp.Domain.Entities.LearningPathEnrollment> LearningPathEnrollments { get; }
        IRepository<Document> Documents { get; }
        IRepository<SubLesson> SubLessons { get; }
        IRepository<CourseTypeLookup> CourseTypeLookups { get; }
        IRepository<UserLevelLookup> UserLevelLookups { get; }
        IRepository<PasswordResetOtp> PasswordResetOtps { get; }
        IRepository<SystemSetting> SystemSettings { get; }

        Task<int> SaveChangesAsync();
        Task BeginTransactionAsync();
        Task CommitTransactionAsync();
        Task RollbackTransactionAsync();
    }
}
