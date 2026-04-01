using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace SkillUp.Application.DTOs
{
    public class UpdateLessonDto
    {
        [MaxLength(200, ErrorMessage = "Tiêu đề bài học không được vượt quá 200 ký tự")]
        public string? Title { get; set; }
        
        [MaxLength(1000, ErrorMessage = "Mô tả không được vượt quá 1000 ký tự")]
        public string? Description { get; set; }
        public string? Url { get; set; }
        public string? PublicId { get; set; }
        public int? OrderIndex { get; set; }
    }

    /// <summary>
    /// DTO for updating lesson via form data (with file upload)
    /// </summary>
    public class UpdateLessonFormDto
    {
        [MaxLength(200, ErrorMessage = "Tiêu đề bài học không được vượt quá 200 ký tự")]
        public string? Title { get; set; }
        
        [MaxLength(1000, ErrorMessage = "Mô tả không được vượt quá 1000 ký tự")]
        public string? Description { get; set; }
        /// <summary>
        /// Lesson file (optional). If provided, old file will be automatically deleted.
        /// </summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// DTO for reordering lessons (drag and drop)
    /// </summary>
    public class ReorderLessonsDto
    {
        public int CourseId { get; set; }
        public List<LessonOrderItem> Lessons { get; set; } = new List<LessonOrderItem>();
    }

    /// <summary>
    /// Item in reorder request
    /// </summary>
    public class LessonOrderItem
    {
        public int LessonId { get; set; }
        public int OrderIndex { get; set; }
    }
}
