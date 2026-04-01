using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class Lesson
    {
        [Key]
        public int LessonId { get; set; }
        
        [Required]
        public int CourseId { get; set; }
        
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;
        
        [MaxLength(1000)]
        public string? Description { get; set; }
        
        [Required]
        [MaxLength(50)]
        public string ContentType { get; set; } = string.Empty; // Video, PDF, Slide, etc.
        
        [MaxLength(500)]
        public string? Url { get; set; }
        
        [MaxLength(300)]
        public string? PublicId { get; set; }
        
        public int OrderIndex { get; set; }
        
        [Required]
        public int CreatedBy { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime? UpdatedAt { get; set; }
        
        public bool IsDeleted { get; set; } = false;

        // Navigation properties
        public virtual Course Course { get; set; } = null!;
        public virtual User Creator { get; set; } = null!;
        public virtual ICollection<SubLesson> SubLessons { get; set; } = new List<SubLesson>();
    }
}
