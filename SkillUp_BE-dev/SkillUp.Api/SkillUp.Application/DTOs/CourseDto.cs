using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace SkillUp.Application.DTOs
{
    public class LecturerCourseApproved
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class EmployeeCourseEnrolled
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public DateTime? StartDate { get; set; }
        public DateTime? Deadline { get; set; }
        public decimal ProgressPct { get; set; }
        //public List<EnrollmentDto> Enrollments { get; set; } = new();

    }
    public class CourseDto
    {
        public int CourseId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Status { get; set; } = string.Empty;
        /// <summary>
        /// Lý do từ chối (rejection reason) khi course bị rejected
        /// </summary>
        public string? RejectionReason { get; set; }
        public string? CourseType { get; set; }
        public int? CourseTypeId { get; set; }
        public string? TargetLevel { get; set; }
        public int? TargetLevelId { get; set; }
        public string? ImageUrl { get; set; }
        /// <summary>
        /// Duration in days
        /// </summary>
        public int? Duration { get; set; }
        public int CreatedBy { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        /// <summary>
        /// Avatar URL của giảng viên (người tạo course)
        /// </summary>
        public string? LecturerImageUrl { get; set; }
        /// <summary>
        /// QuizId chính của course (nếu có)
        /// </summary>
        public int? QuizId { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsEnrolled { get; set; } // User đã enroll vào course này hay chưa
        public DateTime? Deadline { get; set; } // Deadline của enrollment (nếu đã enroll)
        public decimal ProgressPct { get; set; }
        public string ProgressStatus { get; set; } = "NotStarted";
        public int CompletedLessons { get; set; }
        public int TotalLessons { get; set; }
        public List<LessonDto> Lessons { get; set; } = new List<LessonDto>();
        public List<DocumentDto> Documents { get; set; } = new List<DocumentDto>();
        public List<FeedbackDto> Feedbacks { get; set; } = new List<FeedbackDto>();
        public List<CommentDto> Comments { get; set; } = new List<CommentDto>();
        public QuizDto? Quiz { get; set; }
    }

    /// <summary>
    /// DTO for creating course via form data (with file 
    /// )
    /// </summary>
    public class CreateCourseFormDto
    {
        [Required(ErrorMessage = "Tên khóa học không được để trống")]
        [MaxLength(200, ErrorMessage = "Tên khóa học không được vượt quá 200 ký tự")]
        public string Name { get; set; } = string.Empty;
        
        [MaxLength(1000, ErrorMessage = "Mô tả không được vượt quá 1000 ký tự")]
        public string? Description { get; set; }
        public int? CourseTypeId { get; set; }
        public int? TargetLevelId { get; set; }
        /// <summary>
        /// Duration in days
        /// </summary>
        public int? Duration { get; set; }
        /// <summary>
        /// Course image file (optional)
        /// </summary>
        public IFormFile? Image { get; set; }
    }

    public class CreateCourseDto
    {
        [Required(ErrorMessage = "Tên khóa học không được để trống")]
        [MaxLength(200, ErrorMessage = "Tên khóa học không được vượt quá 200 ký tự")]
        public string Name { get; set; } = string.Empty;
        
        [MaxLength(1000, ErrorMessage = "Mô tả không được vượt quá 1000 ký tự")]
        public string? Description { get; set; }
        public int? CourseTypeId { get; set; }
        public int? TargetLevelId { get; set; }
        /// <summary>
        /// Duration in days
        /// </summary>
        public int? Duration { get; set; }
        /// <summary>
        /// Image URL (optional, can be set after upload)
        /// </summary>
        public string? ImageUrl { get; set; }
        /// <summary>
        /// User ID of the creator
        /// </summary>
        public int CreatedBy { get; set; }
    }

    /// <summary>
    /// DTO for updating course via form data (with file upload)
    /// </summary>
    public class UpdateCourseFormDto
    {
        [MaxLength(200, ErrorMessage = "Tên khóa học không được vượt quá 200 ký tự")]
        public string? name { get; set; }
        
        [MaxLength(1000, ErrorMessage = "Mô tả không được vượt quá 1000 ký tự")]
        public string? description { get; set; }
        public int? courseTypeId { get; set; }
        public int? targetLevelId { get; set; }
        //public string? status { get; set; }
        /// <summary>
        /// Duration in days
        /// </summary>
        public int? duration { get; set; }
        /// <summary>
        /// Course image file (optional)
        /// </summary>
        public IFormFile? image { get; set; }
    }

    public class UpdateCourseDto
    {
        [MaxLength(200, ErrorMessage = "Tên khóa học không được vượt quá 200 ký tự")]
        public string? Name { get; set; }
        
        [MaxLength(1000, ErrorMessage = "Mô tả không được vượt quá 1000 ký tự")]
        public string? Description { get; set; }
        public int? CourseTypeId { get; set; }
        public int? TargetLevelId { get; set; }
        public string? Status { get; set; }
        /// <summary>
        /// Lý do từ chối (rejection reason) - bắt buộc khi Status = Rejected
        /// </summary>
        [MaxLength(1000, ErrorMessage = "Lý do từ chối không được vượt quá 1000 ký tự")]
        public string? RejectionReason { get; set; }
        /// <summary>
        /// Duration in days
        /// </summary>
        public int? Duration { get; set; }
        /// <summary>
        /// Image URL (optional, can be set after upload)
        /// </summary>
        public string? ImageUrl { get; set; }
    }

    public class UpdateCourseStatusRequest
    {
        [Required]
        [MaxLength(30)]
        public string Status { get; set; } = string.Empty;
        
        /// <summary>
        /// Lý do từ chối (rejection reason) - bắt buộc khi Status = Rejected
        /// </summary>
        [MaxLength(1000)]
        public string? RejectionReason { get; set; }
    }

    public class LessonDto
    {
        public int LessonId { get; set; }
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string ContentType { get; set; } = string.Empty;
        public string? Url { get; set; }
        public string? PublicId { get; set; }
        public int OrderIndex { get; set; }
        public int TotalDuration { get; set; } // Tổng thời gian (giây) của tất cả sublessons trong lesson
        public int TotalSubLessons { get; set; }
        public int CompletedSubLessons { get; set; }
        public decimal ProgressPct { get; set; }
        public string ProgressStatus { get; set; } = "NotStarted";
        public List<SubLessonDto> SubLessons { get; set; } = new List<SubLessonDto>();
    }

    public class CreateLessonDto
    {
        public int CourseId { get; set; }
        
        [Required(ErrorMessage = "Tiêu đề bài học không được để trống")]
        [MaxLength(200, ErrorMessage = "Tiêu đề bài học không được vượt quá 200 ký tự")]
        public string Title { get; set; } = string.Empty;
        
        [MaxLength(1000, ErrorMessage = "Mô tả không được vượt quá 1000 ký tự")]
        public string? Description { get; set; }
        
        public int? CreatedBy { get; set; }
    }

    /// <summary>
    /// DTO for creating lesson - chỉ cần title và description
    /// </summary>
    public class CreateLessonRequest
    {
        [Required(ErrorMessage = "Tiêu đề bài học không được để trống")]
        [MaxLength(200, ErrorMessage = "Tiêu đề bài học không được vượt quá 200 ký tự")]
        public string Title { get; set; } = string.Empty;
        
        [MaxLength(1000, ErrorMessage = "Mô tả không được vượt quá 1000 ký tự")]
        public string? Description { get; set; }
    }

    public class LecturerCourseDto
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string? CourseType { get; set; }
        public int? Duration { get; set; }
        public string? Level { get; set; } = string.Empty; // Lấy từ User.Level
        public string Status { get; set; } = string.Empty;
        /// <summary>
        /// Lý do từ chối (rejection reason) khi course bị rejected
        /// </summary>
        public string? RejectionReason { get; set; }
    }
    /// <summary>
    /// DTO for user to view courses with simplified information
    /// </summary>
    public class UserCourseViewDto
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string? Level { get; set; } 
        public int TotalLesson { get; set; } // Tổng số sub-lessons trong course
        public int TotalDuration { get; set; } // Tổng duration (giây) của tất cả sublessons
        public string CreatorName { get; set; } = string.Empty; // Tên người tạo course
        public string? ImageUrl { get; set; }
        public bool IsEnrolled { get; set; } // User đã enroll vào course này hay chưa
        public DateTime? Deadline { get; set; } // Deadline của enrollment (nếu đã enroll)
    }

    /// <summary>
    /// DTO for /api/course/me endpoint - My enrolled courses
    /// </summary>
    public class MyEnrolledCourseDto
    {
        public int CourseId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int? CourseTypeId { get; set; }
        public int? TargetLevelId { get; set; }
        public decimal ProgressPct { get; set; }
        public string? Image { get; set; } // ImageUrl
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime? StartDay { get; set; } // Ngày enroll vào course (StartedAt)
        public DateTime? EndDate { get; set; } // StartDay + Duration của khóa học
        public bool IsEnrolled { get; set; } // Luôn true vì đây là API lấy courses đã enroll
        public string Status { get; set; } = string.Empty; // Trạng thái tiến trình: NotStarted, InProgress, Completed, Failed
    }

    /// <summary>
    /// DTO for course management (Manager view)
    /// </summary>
    public class CourseForManagementDto
    {
        public int CourseId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        /// <summary>
        /// Lý do từ chối (rejection reason) khi course bị rejected
        /// </summary>
        public string? RejectionReason { get; set; }
        public string? CourseType { get; set; }
        public int? CourseTypeId { get; set; }
        public string? TargetLevel { get; set; }
        public int? TargetLevelId { get; set; }
        //public string? ImageUrl { get; set; }
        /// <summary>
        /// Duration in days
        /// </summary>
        public int? Duration { get; set; }
        public int CreatedBy { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        /// <summary>
        /// Avatar URL của giảng viên (người tạo course)
        /// </summary>
        //public string? LecturerImageUrl { get; set; }
        /// <summary>
        /// QuizId chính của course (nếu có)
        /// </summary>
        //public int? QuizId { get; set; }
        public DateTime CreatedAt { get; set; }
        //public decimal ProgressPct { get; set; }
        //public int TotalLessons { get; set; }
        //public List<LessonDto> Lessons { get; set; } = new List<LessonDto>();
        //public List<DocumentDto> Documents { get; set; } = new List<DocumentDto>();
        //public QuizDto? Quiz { get; set; }
    }
}
