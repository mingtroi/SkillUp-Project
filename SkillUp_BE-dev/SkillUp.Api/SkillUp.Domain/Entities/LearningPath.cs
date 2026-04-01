using System.ComponentModel.DataAnnotations;
using SkillUp.Domain.Enums;

namespace SkillUp.Domain.Entities
{
    public class LearningPath
    {
        [Key]
        public int LearningPathId { get; set; }
        
        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;
        
        [MaxLength(1000)]
        public string? Description { get; set; }

        // Level from UserLevelLookup (same as Course.TargetLevel)
        [MaxLength(50)]
        public string? Level { get; set; }

        public int? LevelId { get; set; }

        // Duration: Tự động tính từ courses, không lưu trong DB
        // public int? Duration { get; set; } // Đã xóa - tính động từ courses

        [Required]
        public int CreatedBy { get; set; }

        public LearningPathStatus Status { get; set; } = LearningPathStatus.Active;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public bool IsDeleted { get; set; } = false;

        // Navigation properties
        public virtual User Creator { get; set; } = null!;
        public virtual UserLevelLookup? TargetLevelLookup { get; set; }
        public virtual ICollection<LearningPathItem> LearningPathItems { get; set; } = new List<LearningPathItem>();
    }
}
