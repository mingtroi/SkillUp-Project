using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class SubLessonProgress
    {
        [Key]
        public int SubLessonProgressId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int SubLessonId { get; set; }

        [Required]
        public int LessonId { get; set; }

        [Required]
        public int CourseId { get; set; }

        public bool IsCompleted { get; set; } = false;

        public DateTime? CompletedAt { get; set; }

        public DateTime LastAccessedAt { get; set; } = DateTime.UtcNow;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public bool IsDeleted { get; set; } = false;

        // Navigation properties
        public virtual User User { get; set; } = null!;
        public virtual SubLesson SubLesson { get; set; } = null!;
        public virtual Lesson Lesson { get; set; } = null!;
        public virtual Course Course { get; set; } = null!;
    }
}



