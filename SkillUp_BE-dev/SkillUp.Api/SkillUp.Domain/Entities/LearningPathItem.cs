using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class LearningPathItem
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        public int LearningPathId { get; set; }
        
        [Required]
        public int CourseId { get; set; }
        
        [MaxLength(500)]
        public string? Description { get; set; }
        
        public int OrderIndex { get; set; }
        
        public bool IsMandatory { get; set; } = true;

        // Navigation properties
        public virtual LearningPath LearningPath { get; set; } = null!;
        public virtual Course Course { get; set; } = null!;
    }
}
