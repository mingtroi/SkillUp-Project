using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class QuizAttempt
    {
        [Key]
        public int AttemptId { get; set; }
        
        [Required]
        public int QuizId { get; set; }
        
        [Required]
        public int UserId { get; set; }
        
        public DateTime StartedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime? SubmittedAt { get; set; }
        
        public decimal? Score { get; set; }
        
        public bool? Passed { get; set; }

        // Navigation properties
        public virtual Quiz Quiz { get; set; } = null!;
        public virtual User User { get; set; } = null!;
        public virtual ICollection<QuizAttemptAnswer> QuizAttemptAnswers { get; set; } = new List<QuizAttemptAnswer>();
    }
}
