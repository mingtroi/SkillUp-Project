using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class LearningPathEnrollment
    {
        [Key]
        public int LearningPathEnrollmentId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int LearningPathId { get; set; }

        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = "Enrolled"; // Enrolled, InProgress, Completed, Dropped

        [MaxLength(50)]
        public string EnrollmentType { get; set; } = "self-enrolled"; // "assigned" hoặc "self-enrolled"

        public decimal ProgressPct { get; set; } = 0;

        public DateTime? StartedAt { get; set; }

        public DateTime? CompletedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public bool IsDeleted { get; set; } = false;

        public bool IsActive { get; set; } = true; // true = hiển thị, false = ẩn (unenrolled nhưng giữ data)

        // Navigation properties
        public virtual User User { get; set; } = null!;
        public virtual LearningPath LearningPath { get; set; } = null!;
    }
}


