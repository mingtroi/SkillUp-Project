namespace SkillUp.Application.DTOs
{
    public class EnrollmentDto
    {
        public int EnrollmentId { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public decimal ProgressPct { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? Deadline { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<LessonDto> Lessons { get; set; } = new List<LessonDto>();
    }

    public class CreateEnrollmentDto
    {
        public int UserId { get; set; }
        public int CourseId { get; set; }
        // Deadline sẽ được tính tự động từ Duration của course
    }

    public class UpdateEnrollmentDto
    {
        public string Status { get; set; } = string.Empty;
        public decimal ProgressPct { get; set; }
        public DateTime? Deadline { get; set; }
    }

    /// <summary>
    /// DTO cho danh sách course mà user đã enroll
    /// </summary>
    public class UserEnrolledCourseDto
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public DateTime? StartedAt { get; set; }
        public DateTime? Deadline { get; set; }
        public decimal ProgressPct { get; set; }
    }
}
