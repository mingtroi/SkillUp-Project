using Microsoft.AspNetCore.Http;

namespace SkillUp.Application.DTOs
{
    public class PagedResult<T>
    {
        public int Total { get; set; }
        public IEnumerable<T> Items { get; set; } = Enumerable.Empty<T>();
        public int Page { get; set; }
        public int PageSize { get; set; }
    }

    public class ActivateUserRequest
    {
        public bool Active { get; set; }
    }
    public class UserDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public string? Phone { get; set; }
        public string? Location { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public string? Level { get; set; }
        public int? LevelId { get; set; }
        public bool Active { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<string> Roles { get; set; } = new List<string>();
    }

    public class UserResponse
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public string? Phone { get; set; }
        public string? Location { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public string? Level { get; set; }
        public int? LevelId { get; set; }
        public bool Active { get; set; }
        public DateTime CreatedAt { get; set; }
        public string[] Roles { get; set; } = Array.Empty<string>();
    }

    public class CreateUserDto
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Location { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public int? LevelId { get; set; }
        public List<int> RoleIds { get; set; } = new List<int>();
    }

    public class UpdateUserDto
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Location { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public int? LevelId { get; set; }
        public bool Active { get; set; }
        public List<int> RoleIds { get; set; } = new List<int>();
    }
    public class UpdateUserRoleDto
    {
        public List<int> RoleIds { get; set; } = new List<int>();
    }

    public class UpdateUserLevelRequest
    {
        public int? LevelId { get; set; }
    }

    public class UserCourseDto
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool Completed { get; set; }
    }

    public class UpdateUserWithAvatarRequest
    {
        public string FullName { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Location { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public IFormFile? Avatar { get; set; }
    }

    public class UpdateMyProfileDto
    {
        public string FullName { get; set; }
        public string? Phone { get; set; }
        public string? Location { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; }
    }

    /// <summary>
    /// DTO for Employee list view (Manager can see)
    /// </summary>
    public class EmployeeForManagerDto
    {
        public int UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int? LevelId { get; set; }
        public string? Level { get; set; }
        public string Role { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public bool Status { get; set; }
        public int TotalCourseEnroll { get; set; }
        /// <summary>
        /// Trung bình phần trăm progress của tất cả các khóa học đã enroll
        /// </summary>
        public decimal AllCourseProgress { get; set; }
    }

    /// <summary>
    /// DTO for Lecturer list view (Manager can see)
    /// </summary>
    public class LecturerForManagerDto
    {
        public int UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public bool Status { get; set; }
        public int TotalCourseCreate { get; set; }
    }

    /// <summary>
    /// DTO for user detail statistics (for user table display)
    /// </summary>
    public class UserDetailStatisticsDto
    {
        public int UserId { get; set; }
        public string? AvatarUrl { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Level { get; set; }
        public UserCourseStatistics Course { get; set; } = new UserCourseStatistics();
        public decimal CompletionRate { get; set; } // Tổng khóa học completed / tổng tất cả khóa học đã hoàn thành
        public decimal LearningTime { get; set; } // Tổng thời gian học (giờ) - tổng duration của tất cả sublessons đã enroll
        public decimal? QuizScore { get; set; } // Trung bình quiz score của các course completed/failed
        public decimal? AvgProgress { get; set; } // Trung bình ProgressPct của tất cả LearningProgresses (Status != 'NotStarted')
        public DateTime? LastActivity { get; set; } // LastAccessedAt từ LearningProgresses
        public string Status { get; set; } = string.Empty; // Active/Inactive
    }

    /// <summary>
    /// Course statistics for a user
    /// </summary>
    public class UserCourseStatistics
    {
        public int Total { get; set; } // Tổng số course
        public int Completed { get; set; } // Số course đã hoàn thành
        public int InProgress { get; set; } // Số course đang học
        public int Failed { get; set; } // Số course đã fail
    }
}
