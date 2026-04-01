using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class SubLesson
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int LessonId { get; set; } // Lesson cha

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        [Required]
        public int Duration { get; set; } // seconds

        [Required]
        public int OrderIndex { get; set; }

        [Required]
        [MaxLength(50)]
        public string ContentType { get; set; } = string.Empty; // Video, PDF, etc.

        [MaxLength(500)]
        public string? ContentUrl { get; set; }

        [MaxLength(300)]
        public string? PublicId { get; set; } // để xóa Cloudinary

        public long? FileSizeBytes { get; set; }

        [Required]
        public int CreatedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public bool IsDeleted { get; set; } = false;

        // Navigation properties
        public virtual Lesson Lesson { get; set; } = null!;
        public virtual User Creator { get; set; } = null!;
    }
}

