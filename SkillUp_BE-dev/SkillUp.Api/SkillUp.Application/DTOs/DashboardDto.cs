namespace SkillUp.Application.DTOs
{
    // DTO cho dashboard admin - thống kê tổng quan
    public class AdminDashboardDto
    {
        // Tổng số liệu cơ bản
        public int TotalUsers { get; set; }
        public int TotalCourses { get; set; }
        public int TotalLearningPaths { get; set; }
        public int TotalQuizzes { get; set; }
        public int TotalLessons { get; set; }
        public int TotalLessonsInLearningPaths { get; set; }
        
        // Thống kê hoàn thành
        public int CompletedCourses { get; set; }
        public int CompletedLearningPaths { get; set; }
        public decimal CourseCompletionRate { get; set; }
        public decimal LearningPathCompletionRate { get; set; }
        
        // Thống kê enrollment
        public int InProgressCourses { get; set; }
        public int NotStartedCourses { get; set; }
        public int ActiveUsers { get; set; }
        
        // Thống kê chi tiết theo khóa học
        public List<CourseDetailStats> CourseDetails { get; set; } = new List<CourseDetailStats>();
        public List<LearningPathDetailStats> LearningPathDetails { get; set; } = new List<LearningPathDetailStats>();
        public List<MonthlyStats> MonthlyStats { get; set; } = new List<MonthlyStats>();
    }

    // DTO cho dashboard manager - tiến độ nhân viên
    public class ManagerDashboardDto
    {
        public int TotalEmployees { get; set; }
        public int TotalLecturer{ get; set; }
        public decimal OverallCompletionRate { get; set; }
        public List<EmployeeProgress> EmployeeProgresses { get; set; } = new List<EmployeeProgress>();
        public List<CourseProgressStats> CourseProgress { get; set; } = new List<CourseProgressStats>();
        public List<LearningPathProgressStats> LearningPathProgress { get; set; } = new List<LearningPathProgressStats>();
    }

    // Thống kê chi tiết khóa học
    public class CourseDetailStats
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string CourseType { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int TotalLessons { get; set; }
        public int TotalEnrollments { get; set; }
        public int CompletedEnrollments { get; set; }
        public int InProgressEnrollments { get; set; }
        public int NotStartedEnrollments { get; set; }
        public decimal CompletionRate { get; set; }
        public decimal AverageProgress { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // Thống kê chi tiết learning path
    public class LearningPathDetailStats
    {
        public int LearningPathId { get; set; }
        public string LearningPathName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int TotalCourses { get; set; }
        public int TotalLessons { get; set; }
        public int TotalEnrollments { get; set; }
        public int CompletedEnrollments { get; set; }
        public int InProgressEnrollments { get; set; }
        public decimal CompletionRate { get; set; }
        public decimal AverageProgress { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // Thống kê theo tháng
    public class MonthlyStats
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int NewUsers { get; set; }
        public int NewCourses { get; set; }
        public int NewLearningPaths { get; set; }
        public int CompletedCourses { get; set; }
        public int CompletedLearningPaths { get; set; }
        public decimal CourseCompletionRate { get; set; }
        public decimal LearningPathCompletionRate { get; set; }
    }

    // Tiến độ nhân viên
    public class EmployeeProgress
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int TotalCourseEnrollments { get; set; }
        public int CompletedCourses { get; set; }
        public int InProgressCourses { get; set; }
        public int TotalLearningPathEnrollments { get; set; }
        public int CompletedLearningPaths { get; set; }
        public int InProgressLearningPaths { get; set; }
        public decimal OverallCourseProgress { get; set; }
        public decimal OverallLearningPathProgress { get; set; }
        public DateTime LastActivity { get; set; }
        public List<CourseProgress> CourseProgresses { get; set; } = new List<CourseProgress>();
        public List<LearningPathProgress> LearningPathProgresses { get; set; } = new List<LearningPathProgress>();
    }

    // Tiến độ khóa học của nhân viên
    public class CourseProgress
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty; // Enrolled, InProgress, Completed, Dropped
        public decimal ProgressPct { get; set; }
        public int CompletedLessons { get; set; }
        public int TotalLessons { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }

    // Tiến độ learning path của nhân viên
    public class LearningPathProgress
    {
        public int LearningPathId { get; set; }
        public string LearningPathName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public decimal ProgressPct { get; set; }
        public int CompletedCourses { get; set; }
        public int TotalCourses { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }

    // Thống kê tiến độ khóa học
    public class CourseProgressStats
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public int TotalEnrollments { get; set; }
        public int CompletedEnrollments { get; set; }
        public int InProgressEnrollments { get; set; }
        public int NotStartedEnrollments { get; set; }
        public decimal CompletionRate { get; set; }
        public decimal AverageProgress { get; set; }
    }

    // Thống kê tiến độ learning path
    public class LearningPathProgressStats
    {
        public int LearningPathId { get; set; }
        public string LearningPathName { get; set; } = string.Empty;
        public int TotalEnrollments { get; set; }
        public int CompletedEnrollments { get; set; }
        public int InProgressEnrollments { get; set; }
        public int NotStartedEnrollments { get; set; }
        public decimal CompletionRate { get; set; }
        public decimal AverageProgress { get; set; }
    }

    // DTO cho enrollments theo user với thông tin learning path
    public class UserEnrollmentDetailsDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int TotalEnrolledCourses { get; set; } // Tổng số courses user đã enroll
        public List<UserEnrollmentInfo> Enrollments { get; set; } = new List<UserEnrollmentInfo>();
    }

    // Thông tin enrollment của user
    public class UserEnrollmentInfo
    {
        public int EnrollmentId { get; set; }
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string CourseType { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty; // Enrolled, InProgress, Completed, Dropped
        public decimal ProgressPct { get; set; }
        public int CompletedLessons { get; set; }
        public int TotalLessons { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public List<UserLearningPathInfo> LearningPaths { get; set; } = new List<UserLearningPathInfo>();
    }

    // Thông tin learning path mà course thuộc về
    public class UserLearningPathInfo
    {
        public int LearningPathId { get; set; }
        public string LearningPathName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int CourseOrder { get; set; } // Thứ tự course trong learning path (bắt đầu từ 0)
        public bool IsCompleted { get; set; } // Course này đã hoàn thành trong learning path chưa
        public string LearningPathStatus { get; set; } = string.Empty; // Trạng thái của learning path này
    }

    // DTO cho bảng hiển thị thông tin người dùng (như trong hình ảnh)
    public class UserTableDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public int TotalCourses { get; set; } // Tổng số khóa học đã đăng ký
        public decimal AllCourseProgress { get; set; } // Tiến độ trung bình của tất cả khóa học
        public string Status { get; set; } = string.Empty; // Active/Inactive
        //public string ProfileImageUrl { get; set; } = string.Empty; // URL ảnh đại diện
        public DateTime LastActivity { get; set; } // Hoạt động cuối cùng
        public bool IsSelected { get; set; } = false; // Checkbox trong bảng
    }

    // DTO cho danh sách bảng người dùng với phân trang
    public class UserTableListDto
    {
        public List<UserTableDto> Users { get; set; } = new List<UserTableDto>();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    }

    // DTO cho dashboard statistics mới
    public class StatisticsDashboardDto
    {
        // Tổng số liệu cơ bản
        public int TotalEmployees { get; set; }
        public int TotalLecturers { get; set; }
        public int TotalCourses { get; set; }
        public int TotalLearningPaths { get; set; }
        
        // Overall rate - trung bình tất cả course progress của các user
        public decimal OverallRate { get; set; }
        
        // Overall Learning Path completion rate - trung bình tất cả learning path progress của các user
        public decimal OverallLearningPathCompletionRate { get; set; }
        
        // Biểu đồ tròn - Phân bổ trạng thái khóa học
        //public List<CourseStatusDistribution> CourseStatusDistribution { get; set; } = new List<CourseStatusDistribution>();
        
        // Biểu đồ cột - Top 5 khóa học có nhiều enrollment nhất
        public List<TopCourseByEnrollment> TopCoursesByEnrollment { get; set; } = new List<TopCourseByEnrollment>();
        
        // Biểu đồ cột - Top 5 nhân viên có tiến độ tốt nhất
        public List<TopEmployeeByProgress> TopEmployeesByProgress { get; set; } = new List<TopEmployeeByProgress>();
        
        // Biểu đồ cột - Top 5 lecturers có nhiều courses nhất
        public List<TopLecturerByCourses> TopLecturersByCourses { get; set; } = new List<TopLecturerByCourses>();
        
        // Tỷ lệ approval courses của mỗi lecturer
        public List<LecturerApprovalRate> LecturerApprovalRates { get; set; } = new List<LecturerApprovalRate>();
        
        // Biểu đồ cột - Top 5 learning paths phổ biến nhất
        public List<TopLearningPathByEnrollment> TopLearningPathsByEnrollment { get; set; } = new List<TopLearningPathByEnrollment>();
        
        // Biểu đồ cột - Số người tham gia mới theo từng tháng
        //public List<MonthlyEnrollmentStats> MonthlyEnrollmentStats { get; set; } = new List<MonthlyEnrollmentStats>();
        
        //// Biểu đồ cột - Số user mới được tạo theo từng tháng
        //public List<MonthlyUserStats> MonthlyUserStats { get; set; } = new List<MonthlyUserStats>();
    }

    // Phân bổ trạng thái khóa học
    public class CourseStatusDistribution
    {
        public string Status { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal Percentage { get; set; }
    }

    // Response cho API course status distribution
    public class CourseStatusDistributionResponse
    {
        public List<CourseStatusDistribution> CourseStatusDistribution { get; set; } = new List<CourseStatusDistribution>();
    }

    // Phân bổ số courses mỗi loại (CourseType)
    public class CourseTypeDistribution
    {
        public string CourseType { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal Percentage { get; set; }
    }

    // Response cho API course type distribution
    public class CourseTypeDistributionResponse
    {
        public List<CourseTypeDistribution> CourseTypeDistribution { get; set; } = new List<CourseTypeDistribution>();
    }

    // Top khóa học theo enrollment
    public class TopCourseByEnrollment
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public int TotalEnrollments { get; set; }
    }

    // Top nhân viên theo tiến độ
    public class TopEmployeeByProgress
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public decimal OverallCourseProgress { get; set; }
    }

    // Top lecturer theo số lượng courses
    public class TopLecturerByCourses
    {
        public int UserId { get; set; }
        public string? AvatarUrl { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int TotalCourses { get; set; }
    }

    // Tỷ lệ approval courses của lecturer
    public class LecturerApprovalRate
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int TotalCourses { get; set; }
        public int ApprovedCourses { get; set; }
        public decimal ApprovalRate { get; set; } // Phần trăm (0-100)
    }

    // Top learning path theo số lượng enrollments
    public class TopLearningPathByEnrollment
    {
        public int LearningPathId { get; set; }
        public string LearningPathName { get; set; } = string.Empty;
        public int TotalEnrollments { get; set; }
    }

    // Thống kê enrollment theo tháng
    public class MonthlyEnrollmentStats
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public string MonthLabel { get; set; } = string.Empty; // VD: "2024-01", "Tháng 1/2024"
        public int NewEnrollments { get; set; } // Số enrollment mới trong tháng
    }

    // Thống kê user mới theo tháng
    public class MonthlyUserStats
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public string MonthLabel { get; set; } = string.Empty; // VD: "2024-01", "Tháng 1/2024"
        public int NewUsers { get; set; } // Số user mới được tạo trong tháng
    }

    // Response cho API monthly enrollment stats riêng
    public class MonthlyEnrollmentStatsResponse
    {
        public int? FilterYear { get; set; } // Năm được filter (null nếu không filter)
        public List<MonthlyEnrollmentStats> MonthlyEnrollmentStats { get; set; } = new List<MonthlyEnrollmentStats>();
    }

    // Response cho API monthly user stats riêng
    public class MonthlyUserStatsResponse
    {
        public int? FilterYear { get; set; } // Năm được filter (null nếu không filter)
        public List<MonthlyUserStats> MonthlyUserStats { get; set; } = new List<MonthlyUserStats>();
    }
        // DTO cho Admin Dashboard theo form FE
    public class DashBoardAdminDto
    {
        public int TotalUser { get; set; }
        public int TotalEmployee { get; set; }
        public int TotalManager { get; set; }
        public int TotalLecturer { get; set; }
        public List<DashBoardAdminChartDto> TotalEmployeeChart { get; set; } = new List<DashBoardAdminChartDto>();
        public List<DashBoardAdminChartDto> TotalManagerChart { get; set; } = new List<DashBoardAdminChartDto>();
        public List<DashBoardAdminChartDto> TotalLecturerChart { get; set; } = new List<DashBoardAdminChartDto>();
    }

    // DTO cho biểu đồ theo tháng
    public class DashBoardAdminChartDto
    {
        public string Month { get; set; } = string.Empty; // Format: "Jan", "Feb", "Mar", etc.
        public int Count { get; set; }
    }
}
