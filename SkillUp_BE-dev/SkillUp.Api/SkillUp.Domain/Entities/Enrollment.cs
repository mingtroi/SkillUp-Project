using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class Enrollment
    {
        [Key]
        public int EnrollmentId { get; set; }
        
        [Required]
        public int UserId { get; set; }
        
        [Required]
        public int CourseId { get; set; }
        
        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = "Enrolled"; // Enrolled, InProgress, Completed, Dropped
        
        public decimal ProgressPct { get; set; } = 0;
        
        public DateTime? StartedAt { get; set; }
        
        public DateTime? CompletedAt { get; set; }
        
        public DateTime? Deadline { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime? UpdatedAt { get; set; }
        
        public bool IsDeleted { get; set; } = false;

        // Navigation properties
        public virtual User User { get; set; } = null!;
        public virtual Course Course { get; set; } = null!;
    }
}
