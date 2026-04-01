using System.ComponentModel.DataAnnotations;

namespace SkillUp.Application.DTOs
{
    public class ImportUserRowDto
    {
        public int RowNumber { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string FullName { get; set; } = string.Empty;

        // Comma-separated role names, e.g., "Employee,Manager"
        public string? Roles { get; set; }

        // Active | Inactive (optional). Default Active
        public string? Status { get; set; }

        // Optional fields you may ignore in service if not used
        public string? Department { get; set; }
        public string? Phone { get; set; }
        public string? Title { get; set; }
        public string? Password { get; set; }
    }

    public class ImportUsersResultDto
    {
        public int TotalRows { get; set; }
        public int SuccessCount { get; set; }
        public int ErrorCount { get; set; }
        public List<ImportUsersRowError> Errors { get; set; } = new();
    }

    public class ImportUsersRowError
    {
        public int RowNumber { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}


