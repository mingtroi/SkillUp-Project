using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class CourseTypeLookup
    {
        [Key]
        public int CourseTypeId { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(250)]
        public string? Description { get; set; }

        public int DisplayOrder { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        public bool IsDeleted { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation
        public virtual ICollection<Course> Courses { get; set; } = new List<Course>();
    }
}

