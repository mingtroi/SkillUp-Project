namespace SkillUp.Application.DTOs
{
    public class LearningPathResponse
    {
        public int LearningPathId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int CreatedBy { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Additional info for frontend
        public int EnrollmentCount { get; set; } = 0;
        public int CourseCount { get; set; } = 0;

        // New fields for Manager Dashboard
        public string? Category { get; set; } // Nullable - FE will show "N/A" if null
        public int TotalEnrolledUsers { get; set; } = 0;
        public decimal? AverageProgress { get; set; } // Nullable - optional field
        public string Status { get; set; } = "Active"; // Mapped from IsDeleted

        // Level and Duration
        public string? Level { get; set; } // Level name from UserLevelLookup
        public int? LevelId { get; set; } // LevelId from UserLevelLookup
        public int? Duration { get; set; } // Duration in hours
    }

    public class CreateLearningPathDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int LevelId { get; set; } // Required: LevelId from UserLevelLookup
        // Duration: Tự động tính từ tổng duration của courses (không nhập thủ công)
    }

    public class UpdateLearningPathDto
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public int? LevelId { get; set; } // Optional: LevelId from UserLevelLookup
        // Duration: Tự động tính từ tổng duration của courses (không nhập thủ công)
    }

    public class UpdateLearningPathStatusDto
    {
        public string Status { get; set; } = string.Empty; // "Active" | "Inactive"
    }

    public class LearningPathItemResponse
    {
        public int Id { get; set; }
        public int LearningPathId { get; set; }
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int OrderIndex { get; set; }
        public bool IsMandatory { get; set; }

        // Course progress tracking
        public decimal ProgressPct { get; set; } = 0;
        public string? EnrollmentStatus { get; set; } // NotStarted, InProgress, Completed, Failed
    }

    public class CreateLearningPathItemDto
    {
        public int CourseId { get; set; }
        public int OrderIndex { get; set; }
        public bool IsMandatory { get; set; } = true;
        public string? Description { get; set; }
    }

    public class UpdateLearningPathItemDto
    {
        public int? OrderIndex { get; set; }
        public bool? IsMandatory { get; set; }
        public string? Description { get; set; }
    }

    public class ReorderLearningPathItemDto
    {
        public int OrderIndex { get; set; }
    }

}
