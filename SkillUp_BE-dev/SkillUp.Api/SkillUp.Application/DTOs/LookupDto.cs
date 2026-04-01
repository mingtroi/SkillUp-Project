namespace SkillUp.Application.DTOs
{
    public class CourseTypeLookupDto
    {
        public int CourseTypeId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; }
    }

    public class CreateCourseTypeLookupDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; } = 0;
        public bool IsActive { get; set; } = true;
    }

    public class UpdateCourseTypeLookupDto : CreateCourseTypeLookupDto
    {
    }

    public class UserLevelLookupDto
    {
        public int LevelId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; }
    }

    public class CreateUserLevelLookupDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; } = 0;
        public bool IsActive { get; set; } = true;
    }

    public class UpdateUserLevelLookupDto : CreateUserLevelLookupDto
    {
    }

    public class ActivateLookupRequest
    {
        public bool IsActive { get; set; }
    }
}

