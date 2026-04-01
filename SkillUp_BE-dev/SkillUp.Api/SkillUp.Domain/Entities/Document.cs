using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class Document
    {
        [Key]
        public int DocumentId { get; set; }
        
        [Required]
        public int CourseId { get; set; }
        
        [Required]
        [MaxLength(255)]
        public string FileName { get; set; } = string.Empty;
        
        [Required]
        [MaxLength(50)]
        public string FileType { get; set; } = string.Empty; // doc, pdf, ppt, xls, etc.
        
        [Required]
        public long FileSize { get; set; } // Size in bytes
        
        [Required]
        [MaxLength(500)]
        public string FileUrl { get; set; } = string.Empty; // URL from Cloudinary
        
        [MaxLength(300)]
        public string? PublicId { get; set; } // Cloudinary public ID
        
        [Required]
        public int CreatedBy { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime? UpdatedAt { get; set; }
        
        public bool IsDeleted { get; set; } = false;

        // Navigation properties
        public virtual Course Course { get; set; } = null!;
        public virtual User Creator { get; set; } = null!;
    }
}


