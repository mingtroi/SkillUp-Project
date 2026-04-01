using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class QuizAttemptAnswer
    {
        [Key]
        public int AttemptAnswerId { get; set; }
        
        [Required]
        public int AttemptId { get; set; }
        
        [Required]
        public int QuestionId { get; set; }
        
        public int? SelectedOptionId { get; set; }
        
        [MaxLength(1000)]
        public string? AnswerText { get; set; }
        
        public bool? IsCorrect { get; set; }

        // Navigation properties
        public virtual QuizAttempt Attempt { get; set; } = null!;
        public virtual Question Question { get; set; } = null!;
        public virtual AnswerOption? SelectedOption { get; set; }
    }
}
