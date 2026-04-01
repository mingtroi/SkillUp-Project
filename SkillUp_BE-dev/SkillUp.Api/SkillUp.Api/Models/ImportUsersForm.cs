using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace SkillUp.Api.Models
{
    public class ImportUsersForm
    {
        [FromForm(Name = "file")]
        [Required]
        public IFormFile File { get; set; } = default!;
        public bool DryRun { get; set; }
        public string? Mode { get; set; }
    }
}


