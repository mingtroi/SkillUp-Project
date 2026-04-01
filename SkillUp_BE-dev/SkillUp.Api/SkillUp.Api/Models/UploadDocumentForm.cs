using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace SkillUp.Api.Models
{
    public class UploadDocumentForm
    {
        [FromForm(Name = "file")]
        [Required]
        public IFormFile File { get; set; } = default!;

        [FromForm(Name = "courseId")]
        [Required]
        public int CourseId { get; set; }
    }

    public class UploadMultipleDocumentsForm
    {
        [FromForm(Name = "files")]
        [Required]
        public List<IFormFile> Files { get; set; } = new List<IFormFile>();

        [FromForm(Name = "courseId")]
        [Required]
        public int CourseId { get; set; }
    }
}


