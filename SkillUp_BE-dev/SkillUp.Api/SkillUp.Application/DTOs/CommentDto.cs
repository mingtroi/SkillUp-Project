using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SkillUp.Application.DTOs
{
    public class CommentDto
    {
        public int CommentId { get; set; }
        public int FeedbackId { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string? UserAvatarUrl { get; set; }
        public string CommentText { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsDeleted { get; set; }
    }

    public class CreateCommentDto
    {
        [Required]
        public int FeedbackId { get; set; }

        [Required]
        [MaxLength(1000)]
        public string CommentText { get; set; } = string.Empty;
    }

    public class UpdateCommentDto
    {
        [MaxLength(1000)]
        public string? CommentText { get; set; }
    }
}
