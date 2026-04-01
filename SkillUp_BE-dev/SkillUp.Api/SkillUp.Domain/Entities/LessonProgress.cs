using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class LessonProgress
    {
        [Key]
        public int LessonProgressId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int LessonId { get; set; }

        [Required]
        public int CourseId { get; set; }

        public decimal ProgressPct { get; set; } = 0; // 0..100

        public int CompletedSubLessons { get; set; } = 0;

        public int TotalSubLessons { get; set; } = 0;

        public string Status { get; set; } = "NotStarted"; // NotStarted, InProgress, Completed

        public DateTime LastAccessedAt { get; set; } = DateTime.UtcNow;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public bool IsDeleted { get; set; } = false;

        // Navigation properties
        public virtual User User { get; set; } = null!;
        public virtual Lesson Lesson { get; set; } = null!;
        public virtual Course Course { get; set; } = null!;
    }
}



