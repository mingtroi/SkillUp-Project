using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class AnswerOption
    {
        [Key]
        public int OptionId { get; set; }
        
        [Required]
        public int QuestionId { get; set; }
        
        [Required]
        [MaxLength(500)]
        public string Content { get; set; } = string.Empty;
        
        public bool IsCorrect { get; set; } = false;

        // Navigation properties
        public virtual Question Question { get; set; } = null!;
        public virtual ICollection<QuizAttemptAnswer> QuizAttemptAnswers { get; set; } = new List<QuizAttemptAnswer>();
    }
}
