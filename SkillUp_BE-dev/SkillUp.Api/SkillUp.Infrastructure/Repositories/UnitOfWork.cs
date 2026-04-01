using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SkillUp.Application.Interfaces;
using SkillUp.Domain.Entities;
using SkillUp.Infrastructure.Data;

namespace SkillUp.Infrastructure.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly SkillUpDbContext _context;
        private readonly Dictionary<Type, object> _repositories;
        private IDbContextTransaction? _transaction;

        public UnitOfWork(SkillUpDbContext context)
        {
            _context = context;
            _repositories = new Dictionary<Type, object>();
        }

        public IRepository<User> Users => GetRepository<User>();
        public IRepository<Role> Roles => GetRepository<Role>();
        public IRepository<UserRole> UserRoles => GetRepository<UserRole>();
        public IRepository<Course> Courses => GetRepository<Course>();
        public IRepository<Lesson> Lessons => GetRepository<Lesson>();
        public IRepository<LearningPath> LearningPaths => GetRepository<LearningPath>();
        public IRepository<LearningPathItem> LearningPathItems => GetRepository<LearningPathItem>();
        public IRepository<Enrollment> Enrollments => GetRepository<Enrollment>();
        public IRepository<Quiz> Quizzes => GetRepository<Quiz>();
        public IRepository<Question> Questions => GetRepository<Question>();
        public IRepository<AnswerOption> AnswerOptions => GetRepository<AnswerOption>();
        public IRepository<QuizAttempt> QuizAttempts => GetRepository<QuizAttempt>();
        public IRepository<QuizAttemptAnswer> QuizAttemptAnswers => GetRepository<QuizAttemptAnswer>();
        public IRepository<Feedback> Feedbacks => GetRepository<Feedback>();
        public IRepository<Comment> Comments => GetRepository<Comment>();
        public IRepository<LearningProgress> LearningProgresses => GetRepository<LearningProgress>();
        public IRepository<LessonProgress> LessonProgresses => GetRepository<LessonProgress>();
        public IRepository<SubLessonProgress> SubLessonProgresses => GetRepository<SubLessonProgress>();
        public IRepository<RefreshToken> RefreshTokens => GetRepository<RefreshToken>();
        public IRepository<LearningPathEnrollment> LearningPathEnrollments => GetRepository<LearningPathEnrollment>();
        public IRepository<Document> Documents => GetRepository<Document>();
        public IRepository<SubLesson> SubLessons => GetRepository<SubLesson>();
        public IRepository<CourseTypeLookup> CourseTypeLookups => GetRepository<CourseTypeLookup>();
        public IRepository<UserLevelLookup> UserLevelLookups => GetRepository<UserLevelLookup>();
        public IRepository<PasswordResetOtp> PasswordResetOtps => GetRepository<PasswordResetOtp>();
        public IRepository<SystemSetting> SystemSettings => GetRepository<SystemSetting>();

        private IRepository<T> GetRepository<T>() where T : class
        {
            var type = typeof(T);
            if (!_repositories.ContainsKey(type))
            {
                _repositories[type] = new Repository<T>(_context);
            }
            return (IRepository<T>)_repositories[type];
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public async Task BeginTransactionAsync()
        {
            _transaction = await _context.Database.BeginTransactionAsync();
        }

        public async Task CommitTransactionAsync()
        {
            if (_transaction != null)
            {
                await _transaction.CommitAsync();
                _transaction.Dispose();
                _transaction = null;
            }
        }

        public async Task RollbackTransactionAsync()
        {
            if (_transaction != null)
            {
                await _transaction.RollbackAsync();
                _transaction.Dispose();
                _transaction = null;
            }
        }

        public void Dispose()
        {
            _transaction?.Dispose();
            _context.Dispose();
        }
    }
}
