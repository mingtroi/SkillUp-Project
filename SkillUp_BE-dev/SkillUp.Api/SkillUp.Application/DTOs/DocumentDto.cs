namespace SkillUp.Application.DTOs
{
    public class DocumentDto
    {
        public int DocumentId { get; set; }
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string FileType { get; set; } = string.Empty; // doc, pdf, ppt, xls, etc.
        public long FileSize { get; set; } // Size in bytes
        public string FileSizeFormatted { get; set; } = string.Empty; // Formatted size (e.g., "2.5 MB")
        public string FileUrl { get; set; } = string.Empty;
        public string? PublicId { get; set; }
        public int CreatedBy { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class CreateDocumentDto
    {
        public int CourseId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string FileType { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public string FileUrl { get; set; } = string.Empty;
        public string? PublicId { get; set; }
    }

    public class UpdateDocumentDto
    {
        public string? FileName { get; set; }
    }
}


