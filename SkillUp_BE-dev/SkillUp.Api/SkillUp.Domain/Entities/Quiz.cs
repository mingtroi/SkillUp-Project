using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class Quiz
    {
        [Key]
        public int QuizId { get; set; }
        
        [Required]
        public int CourseId { get; set; }
        
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;
        
        public decimal PassScore { get; set; } = 70; // Percentage
        
        public int AttemptLimit { get; set; } = 3;
        
        /// <summary>
        /// Time limit in minutes. Null = no time limit.
        /// </summary>
        public int? TimeLimit { get; set; } // Time limit in minutes, null = no limit
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime? UpdatedAt { get; set; }
        
        public bool IsDeleted { get; set; } = false;

        // Navigation properties
        public virtual Course Course { get; set; } = null!;
        public virtual ICollection<Question> Questions { get; set; } = new List<Question>();
        public virtual ICollection<QuizAttempt> QuizAttempts { get; set; } = new List<QuizAttempt>();
    }
}
