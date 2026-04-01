using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SkillUp.Application.DTOs
    {
        public class SubLessonDto
        {
            public int Id { get; set; }
            public int LessonId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int Duration { get; set; } // seconds
        public int OrderIndex { get; set; }
        public string ContentType { get; set; } = string.Empty;
        public string? ContentUrl { get; set; }
        public string? PublicId { get; set; }
        public long? FileSizeBytes { get; set; }
        public int CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
            public bool IsCompleted { get; set; }
            public DateTime? CompletedAt { get; set; }
    }

    public class CreateSubLessonDto
    {
        public int LessonId { get; set; }
        
        [Required(ErrorMessage = "Tiêu đề bài học con không được để trống")]
        [MaxLength(200, ErrorMessage = "Tiêu đề bài học con không được vượt quá 200 ký tự")]
        public string Title { get; set; } = string.Empty;
        
        [MaxLength(1000, ErrorMessage = "Mô tả không được vượt quá 1000 ký tự")]
        public string? Description { get; set; }
        public string? ContentUrl { get; set; } // Video URL
        public int Duration { get; set; } // minutes
        public int? CreatedBy { get; set; }
    }
    public class CreateSubLessonForm
    {
        public int LessonId { get; set; }
        
        [Required(ErrorMessage = "Tiêu đề bài học con không được để trống")]
        [MaxLength(200, ErrorMessage = "Tiêu đề bài học con không được vượt quá 200 ký tự")]
        public string Title { get; set; } = string.Empty;
        
        [MaxLength(1000, ErrorMessage = "Mô tả không được vượt quá 1000 ký tự")]
        public string? Description { get; set; }
        public string? Folder { get; set; }
        public IFormFile? File { get; set; }
    }

    public class UpdateSubLessonForm
    {
        [MaxLength(200, ErrorMessage = "Tiêu đề bài học con không được vượt quá 200 ký tự")]
        public string Title { get; set; } = string.Empty;
        
        [MaxLength(1000, ErrorMessage = "Mô tả không được vượt quá 1000 ký tự")]
        public string? Description { get; set; }
        public string? Folder { get; set; }
        public IFormFile? File { get; set; }
    }

    public class UpdateSubLessonDto
    {
        [MaxLength(200, ErrorMessage = "Tiêu đề bài học con không được vượt quá 200 ký tự")]
        public string Title { get; set; } = string.Empty;
        
        [MaxLength(1000, ErrorMessage = "Mô tả không được vượt quá 1000 ký tự")]
        public string? Description { get; set; }
        public int Duration { get; set; } // seconds
        public int OrderIndex { get; set; }
        public string ContentType { get; set; } = string.Empty;
        public string? ContentUrl { get; set; }
        public string? PublicId { get; set; }
        public long? FileSizeBytes { get; set; }
    }

    public class ReorderSubLessonsDto
    {
        public int LessonId { get; set; }
        public List<SubLessonOrderItem> SubLessons { get; set; } = new List<SubLessonOrderItem>();
    }

    public class SubLessonOrderItem
    {
        public int SubLessonId { get; set; }
        public int OrderIndex { get; set; }
    }
}

