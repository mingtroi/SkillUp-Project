namespace SkillUp.Application.DTOs
{
    public class CourseProgressDto
    {
        public int UserId { get; set; }
        public int CourseId { get; set; }
        public decimal ProgressPct { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime LastAccessedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class UpdateCourseProgressRequest
    {
        public decimal ProgressPct { get; set; }
        public string? Status { get; set; }
    }

    public class LearningPathCourseSummary
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public bool Completed { get; set; }
        public decimal ProgressPct { get; set; }
    }

    public class LearningPathProgressSummary
    {
        public int LearningPathId { get; set; }
        public string LearningPathName { get; set; } = string.Empty;
        public List<LearningPathCourseSummary> Courses { get; set; } = new();
    }

    public class LessonProgressDto
    {
        public int UserId { get; set; }
        public int LessonId { get; set; }
        public int CourseId { get; set; }
        public int CompletedSubLessons { get; set; }
        public int TotalSubLessons { get; set; }
        public decimal ProgressPct { get; set; }
        public string Status { get; set; } = "NotStarted";
        public DateTime LastAccessedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class SubLessonProgressDto
    {
        public int UserId { get; set; }
        public int SubLessonId { get; set; }
        public int LessonId { get; set; }
        public int CourseId { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime LastAccessedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class UpdateSubLessonProgressRequest
    {
        public bool IsCompleted { get; set; }
    }

    public class LearningProgressSnapshotDto
    {
        public CourseProgressDto Course { get; set; } = new();
        public LessonProgressDto Lesson { get; set; } = new();
        public SubLessonProgressDto SubLesson { get; set; } = new();
    }
}


