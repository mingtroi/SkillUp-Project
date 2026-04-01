using System.ComponentModel.DataAnnotations;

namespace SkillUp.Application.DTOs
{
    public class FeedbackDto
    {
        public int FeedbackId { get; set; }
        //public string Title { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string? UserAvatarUrl { get; set; }
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsDeleted { get; set; }
        public List<CommentDto> Comments { get; set; } = new List<CommentDto>();
    }

    public class CreateFeedbackDto
    {
        //[Required]
        //[MaxLength(200)]
        //public string Title { get; set; } = string.Empty;
        
        [Required]
        public int CourseId { get; set; }
        
        [Required]
        [MaxLength(2000)]
        public string Content { get; set; } = string.Empty;
    }

    public class UpdateFeedbackDto
    {
        [MaxLength(200)]
        public string? Title { get; set; }
        
        [MaxLength(2000)]
        public string? Content { get; set; }
    }

    
}
