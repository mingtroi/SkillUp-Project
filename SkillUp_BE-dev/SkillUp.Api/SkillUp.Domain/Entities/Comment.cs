using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class Comment
    {
        [Key]
        public int CommentId { get; set; }
        
        [Required]
        public int FeedbackId { get; set; }
        
        [Required]
        public int UserId { get; set; }
        
        [Required]
        [MaxLength(1000)]
        public string CommentText { get; set; } = string.Empty;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime? UpdatedAt { get; set; }
        
        public bool IsDeleted { get; set; } = false;

        // Navigation properties
        public virtual Feedback Feedback { get; set; } = null!;
        public virtual User User { get; set; } = null!;
    }
}
