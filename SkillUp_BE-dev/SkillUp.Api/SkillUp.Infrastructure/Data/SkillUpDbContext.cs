using Microsoft.EntityFrameworkCore;
using SkillUp.Domain.Entities;

namespace SkillUp.Infrastructure.Data
{
    public class SkillUpDbContext : DbContext
    {
        public SkillUpDbContext(DbContextOptions<SkillUpDbContext> options) : base(options)
        {
        }

        // DbSets
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<Lesson> Lessons { get; set; }
        public DbSet<SubLesson> SubLessons { get; set; }
        public DbSet<LearningPath> LearningPaths { get; set; }
        public DbSet<LearningPathItem> LearningPathItems { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<Quiz> Quizzes { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<AnswerOption> AnswerOptions { get; set; }
        public DbSet<QuizAttempt> QuizAttempts { get; set; }
        public DbSet<QuizAttemptAnswer> QuizAttemptAnswers { get; set; }
        public DbSet<Feedback> Feedbacks { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<LearningProgress> LearningProgresses { get; set; }
        public DbSet<LessonProgress> LessonProgresses { get; set; }
        public DbSet<SubLessonProgress> SubLessonProgresses { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<LearningPathEnrollment> LearningPathEnrollments { get; set; }
        public DbSet<Document> Documents { get; set; }
        public DbSet<CourseTypeLookup> CourseTypeLookups { get; set; }
        public DbSet<UserLevelLookup> UserLevelLookups { get; set; }
        public DbSet<PasswordResetOtp> PasswordResetOtps { get; set; }
        public DbSet<SystemSetting> SystemSettings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure UserRole composite key
            modelBuilder.Entity<UserRole>()
                .HasKey(ur => new { ur.UserId, ur.RoleId });

            // Configure User relationships
            modelBuilder.Entity<User>()
                .HasMany(u => u.UserRoles)
                .WithOne(ur => ur.User)
                .HasForeignKey(ur => ur.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<User>()
                .HasMany(u => u.CreatedCourses)
                .WithOne(c => c.Creator)
                .HasForeignKey(c => c.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<User>()
                .HasMany(u => u.CreatedLessons)
                .WithOne(l => l.Creator)
                .HasForeignKey(l => l.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<User>()
                .HasMany(u => u.CreatedLearningPaths)
                .WithOne(lp => lp.Creator)
                .HasForeignKey(lp => lp.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<User>()
                .HasMany(u => u.CreatedDocuments)
                .WithOne(d => d.Creator)
                .HasForeignKey(d => d.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<User>()
                .HasOne(u => u.LevelLookup)
                .WithMany(l => l.Users)
                .HasForeignKey(u => u.LevelId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure Role relationships
            modelBuilder.Entity<Role>()
                .HasMany(r => r.UserRoles)
                .WithOne(ur => ur.Role)
                .HasForeignKey(ur => ur.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure Course relationships
            modelBuilder.Entity<Course>()
                .HasMany(c => c.Lessons)
                .WithOne(l => l.Course)
                .HasForeignKey(l => l.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure Lesson relationships
            modelBuilder.Entity<Lesson>()
                .HasMany(l => l.SubLessons)
                .WithOne(sl => sl.Lesson)
                .HasForeignKey(sl => sl.LessonId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure SubLesson relationships
            modelBuilder.Entity<SubLesson>()
                .HasOne(sl => sl.Creator)
                .WithMany()
                .HasForeignKey(sl => sl.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);

            // Course fields mapping
            modelBuilder.Entity<Course>()
                .Property(c => c.Status)
                .HasMaxLength(30)
                .IsRequired()
                .HasDefaultValue("Draft");

            modelBuilder.Entity<Course>()
                .Property(c => c.CourseType)
                .HasMaxLength(100);

            modelBuilder.Entity<Course>()
                .HasMany(c => c.Enrollments)
                .WithOne(e => e.Course)
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Course>()
                .HasMany(c => c.Quizzes)
                .WithOne(q => q.Course)
                .HasForeignKey(q => q.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Course>()
                .HasMany(c => c.Feedbacks)
                .WithOne(f => f.Course)
                .HasForeignKey(f => f.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Course>()
                .HasMany(c => c.LearningPathItems)
                .WithOne(lpi => lpi.Course)
                .HasForeignKey(lpi => lpi.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Course>()
                .HasMany(c => c.Documents)
                .WithOne(d => d.Course)
                .HasForeignKey(d => d.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Course>()
                .HasOne(c => c.CourseTypeLookup)
                .WithMany(ct => ct.Courses)
                .HasForeignKey(c => c.CourseTypeId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Course>()
                .HasOne(c => c.TargetLevelLookup)
                .WithMany(l => l.TargetCourses)
                .HasForeignKey(c => c.TargetLevelId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure LearningPath relationships
            modelBuilder.Entity<LearningPath>()
                .HasMany(lp => lp.LearningPathItems)
                .WithOne(lpi => lpi.LearningPath)
                .HasForeignKey(lpi => lpi.LearningPathId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LearningPath>()
                .HasOne(lp => lp.TargetLevelLookup)
                .WithMany()
                .HasForeignKey(lp => lp.LevelId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure Enrollment relationships
            modelBuilder.Entity<Enrollment>()
                .HasOne(e => e.User)
                .WithMany(u => u.Enrollments)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure LearningPathEnrollment relationships
            modelBuilder.Entity<LearningPathEnrollment>()
                .HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LearningPathEnrollment>()
                .HasOne(e => e.LearningPath)
                .WithMany()
                .HasForeignKey(e => e.LearningPathId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure Quiz relationships
            modelBuilder.Entity<Quiz>()
                .HasMany(q => q.Questions)
                .WithOne(qu => qu.Quiz)
                .HasForeignKey(qu => qu.QuizId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Quiz>()
                .HasMany(q => q.QuizAttempts)
                .WithOne(qa => qa.Quiz)
                .HasForeignKey(qa => qa.QuizId)
                .OnDelete(DeleteBehavior.Cascade);

            // IMPORTANT: One Course can only have ONE final Quiz
            modelBuilder.Entity<Quiz>()
                .HasIndex(q => q.CourseId)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0"); // Only enforce uniqueness for non-deleted quizzes

            // Configure Question relationships
            modelBuilder.Entity<Question>()
                .HasMany(qu => qu.AnswerOptions)
                .WithOne(ao => ao.Question)
                .HasForeignKey(ao => ao.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Question>()
                .HasMany(qu => qu.QuizAttemptAnswers)
                .WithOne(qaa => qaa.Question)
                .HasForeignKey(qaa => qaa.QuestionId)
                .OnDelete(DeleteBehavior.NoAction);

            // Configure AnswerOption relationships
            modelBuilder.Entity<AnswerOption>()
                .HasMany(ao => ao.QuizAttemptAnswers)
                .WithOne(qaa => qaa.SelectedOption)
                .HasForeignKey(qaa => qaa.SelectedOptionId)
                .OnDelete(DeleteBehavior.NoAction);

            // Configure QuizAttempt relationships
            modelBuilder.Entity<QuizAttempt>()
                .HasOne(qa => qa.User)
                .WithMany(u => u.QuizAttempts)
                .HasForeignKey(qa => qa.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<QuizAttempt>()
                .HasMany(qa => qa.QuizAttemptAnswers)
                .WithOne(qaa => qaa.Attempt)
                .HasForeignKey(qaa => qaa.AttemptId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure Feedback relationships
            modelBuilder.Entity<Feedback>()
                .HasOne(f => f.User)
                .WithMany(u => u.Feedbacks)
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Feedback>()
                .HasMany(f => f.Comments)
                .WithOne(c => c.Feedback)
                .HasForeignKey(c => c.FeedbackId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure Comment relationships
            modelBuilder.Entity<Comment>()
                .HasOne(c => c.User)
                .WithMany(u => u.Comments)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // Configure indexes
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // Configure decimal precision
            modelBuilder.Entity<Enrollment>()
                .Property(e => e.ProgressPct)
                .HasPrecision(5, 2);

            modelBuilder.Entity<LearningPathEnrollment>()
                .Property(e => e.ProgressPct)
                .HasPrecision(5, 2);

            modelBuilder.Entity<Quiz>()
                .Property(q => q.PassScore)
                .HasPrecision(5, 2);

            modelBuilder.Entity<Question>()
                .Property(q => q.Points)
                .HasPrecision(5, 2);

            modelBuilder.Entity<QuizAttempt>()
                .Property(qa => qa.Score)
                .HasPrecision(5, 2);

            // Configure query filters for soft delete
            modelBuilder.Entity<LearningPath>()
                .HasQueryFilter(lp => !lp.IsDeleted);

            // Unique index to avoid duplicate enrollments per user per learning path
            modelBuilder.Entity<LearningPathEnrollment>()
                .HasIndex(e => new { e.UserId, e.LearningPathId })
                .IsUnique();

            // LearningProgress mapping
            modelBuilder.Entity<LearningProgress>()
                .ToTable("LearningProgresses")
                .HasKey(lp => lp.ProgressId);

            modelBuilder.Entity<LearningProgress>()
                .HasOne(lp => lp.User)
                .WithMany()
                .HasForeignKey(lp => lp.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LearningProgress>()
                .HasOne(lp => lp.Course)
                .WithMany()
                .HasForeignKey(lp => lp.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LearningProgress>()
                .Property(p => p.ProgressPct)
                .HasPrecision(5, 2);

            // Unique index: one progress record per user per course
            modelBuilder.Entity<LearningProgress>()
                .HasIndex(lp => new { lp.UserId, lp.CourseId })
                .IsUnique();

            modelBuilder.Entity<LearningProgress>()
                .HasQueryFilter(lp => !lp.IsDeleted);

            // LessonProgress mapping
            modelBuilder.Entity<LessonProgress>()
                .ToTable("LessonProgresses")
                .HasKey(lp => lp.LessonProgressId);

            modelBuilder.Entity<LessonProgress>()
                .HasOne(lp => lp.User)
                .WithMany()
                .HasForeignKey(lp => lp.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LessonProgress>()
                .HasOne(lp => lp.Lesson)
                .WithMany()
                .HasForeignKey(lp => lp.LessonId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<LessonProgress>()
                .HasOne(lp => lp.Course)
                .WithMany()
                .HasForeignKey(lp => lp.CourseId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<LessonProgress>()
                .Property(p => p.ProgressPct)
                .HasPrecision(5, 2);

            // Unique index: one progress record per user per lesson
            modelBuilder.Entity<LessonProgress>()
                .HasIndex(lp => new { lp.UserId, lp.LessonId })
                .IsUnique();

            modelBuilder.Entity<LessonProgress>()
                .HasQueryFilter(lp => !lp.IsDeleted);

            // SubLessonProgress mapping
            modelBuilder.Entity<SubLessonProgress>()
                .ToTable("SubLessonProgresses")
                .HasKey(slp => slp.SubLessonProgressId);

            modelBuilder.Entity<SubLessonProgress>()
                .HasOne(slp => slp.User)
                .WithMany()
                .HasForeignKey(slp => slp.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SubLessonProgress>()
                .HasOne(slp => slp.SubLesson)
                .WithMany()
                .HasForeignKey(slp => slp.SubLessonId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<SubLessonProgress>()
                .HasOne(slp => slp.Lesson)
                .WithMany()
                .HasForeignKey(slp => slp.LessonId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<SubLessonProgress>()
                .HasOne(slp => slp.Course)
                .WithMany()
                .HasForeignKey(slp => slp.CourseId)
                .OnDelete(DeleteBehavior.NoAction);

            // Unique index: one progress record per user per sublesson
            modelBuilder.Entity<SubLessonProgress>()
                .HasIndex(slp => new { slp.UserId, slp.SubLessonId })
                .IsUnique();

            modelBuilder.Entity<SubLessonProgress>()
                .HasQueryFilter(slp => !slp.IsDeleted);

            // Configure RefreshToken relationships
            modelBuilder.Entity<RefreshToken>()
                .HasOne(rt => rt.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(rt => rt.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure RefreshToken indexes
            modelBuilder.Entity<RefreshToken>()
                .HasIndex(rt => rt.Token)
                .IsUnique();

            modelBuilder.Entity<RefreshToken>()
                .HasIndex(rt => rt.UserId);

            modelBuilder.Entity<RefreshToken>()
                .HasIndex(rt => new { rt.UserId, rt.IsRevoked });

            modelBuilder.Entity<CourseTypeLookup>()
                .HasIndex(ct => ct.Name)
                .IsUnique();

            modelBuilder.Entity<UserLevelLookup>()
                .HasIndex(l => l.Name)
                .IsUnique();

            modelBuilder.Entity<CourseTypeLookup>()
                .HasQueryFilter(ct => !ct.IsDeleted);

            modelBuilder.Entity<UserLevelLookup>()
                .HasQueryFilter(l => !l.IsDeleted);
        }
    }
}
