using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class Course
    {
        [Key]
        public int CourseId { get; set; }
        
        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;
        
        [MaxLength(1000)]
        public string? Description { get; set; }
        
        // Workflow status: Draft, Submitted, Approved, Rejected, Archived
        [MaxLength(30)]
        public string Status { get; set; } = "Draft";

        // Simple classification label, e.g., Technical, SoftSkill, Compliance
        [MaxLength(100)]
        public string? CourseType { get; set; }

        public int? CourseTypeId { get; set; }
        
        // Target user level, e.g., Intern, Junior, Senior, Lead
        [MaxLength(50)]
        public string? TargetLevel { get; set; }

        public int? TargetLevelId { get; set; }
        
        [MaxLength(500)]
        public string? ImageUrl { get; set; }
        
        // Duration in days
        public int? Duration { get; set; }
        
        /// <summary>
        /// Lý do từ chối (rejection reason) khi course bị rejected bởi manager
        /// </summary>
        [MaxLength(1000)]
        public string? RejectionReason { get; set; }
        
        [Required]
        public int CreatedBy { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime? UpdatedAt { get; set; }
        
        public bool IsDeleted { get; set; } = false;

        // Navigation properties
        public virtual User Creator { get; set; } = null!;
        public virtual CourseTypeLookup? CourseTypeLookup { get; set; }
        public virtual UserLevelLookup? TargetLevelLookup { get; set; }
        public virtual ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
        public virtual ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public virtual ICollection<Quiz> Quizzes { get; set; } = new List<Quiz>();
        public virtual ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();
        public virtual ICollection<LearningPathItem> LearningPathItems { get; set; } = new List<LearningPathItem>();
        public virtual ICollection<Document> Documents { get; set; } = new List<Document>();
    }
}
