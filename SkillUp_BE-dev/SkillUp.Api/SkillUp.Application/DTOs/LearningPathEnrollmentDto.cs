namespace SkillUp.Application.DTOs
{
    public class LearningPathEnrollmentDto
    {
        public int LearningPathEnrollmentId { get; set; }
        public int UserId { get; set; }
        public int LearningPathId { get; set; }
        public string LearningPathName { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string EnrollmentType { get; set; } = "self-enrolled"; // "assigned" hoặc "self-enrolled"
        public decimal ProgressPct { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsActive { get; set; } = true;
        public List<LearningPathItemResponse> Items { get; set; } = new();
    }

    public class CreateLearningPathEnrollmentDto
    {
        public int UserId { get; set; }
        public int LearningPathId { get; set; }
        public string? EnrollmentType { get; set; } // "assigned" hoặc "self-enrolled" (default)
    }

    public class UpdateLearningPathEnrollmentDto
    {
        public decimal? ProgressPct { get; set; }
        public string? Status { get; set; }
        public bool? SoftDelete { get; set; }
        public bool? IsActive { get; set; } // true = hiển thị, false = ẩn (unenroll)
    }

    // New DTOs for Manager Dashboard APIs
    public class LearningPathEnrollmentStatisticsDto
    {
        public int TotalEnrollments { get; set; }
        public int ActiveEnrollments { get; set; }
        public int CompletedEnrollments { get; set; }
    }

    public class DetailedEnrollmentDto
    {
        public int LearningPathEnrollmentId { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string? UserAvatar { get; set; }
        public int LearningPathId { get; set; }
        public string LearningPathName { get; set; } = string.Empty;
        public decimal ProgressPct { get; set; }
        public string Status { get; set; } = string.Empty; // NotStarted, InProgress, Completed
        public string EnrollmentType { get; set; } = "self-enrolled"; // "assigned" hoặc "self-enrolled"
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public int TotalCourses { get; set; }
        public int CompletedCourses { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class PagedDetailedEnrollmentsDto
    {
        public List<DetailedEnrollmentDto> Items { get; set; } = new();
        public int Total { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
    }
}


