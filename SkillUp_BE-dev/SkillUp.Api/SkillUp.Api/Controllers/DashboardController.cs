using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.DTOs;
using SkillUp.Application.Services;
using System.Security.Claims;

namespace SkillUp.Api.Controllers
{
    /// <summary>
    /// Dashboard
    /// APIs for dashboard statistics and analytics
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Tags("Dashboard")]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        /// <summary>
        /// Get admin dashboard
        ///// </summary>
        //[HttpGet("admin")]
        //[Authorize(Roles = "Admin,Manager")]
        //public async Task<ActionResult<AdminDashboardDto>> GetAdminDashboard()
        //{
        //    try
        //    {
        //        var dashboard = await _dashboardService.GetAdminDashboardAsync();
        //        return Ok(dashboard);
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, new { message = "Lỗi khi lấy dữ liệu dashboard admin", error = ex.Message });
        //    }
        //}

        /// <summary>
        /// Get manager dashboard
        /// </summary>
        //[HttpGet("manager")]
        //[Authorize(Roles = "Manager,Admin")]
        //public async Task<ActionResult<ManagerDashboardDto>> GetManagerDashboard()
        //{
        //    try
        //    {
        //        var dashboard = await _dashboardService.GetManagerDashboardAsync(0); // teamId không còn sử dụng
        //        return Ok(dashboard);
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, new { message = "Lỗi khi lấy dữ liệu dashboard manager", error = ex.Message });
        //    }
        //}

        /// <summary>
        /// Get statistics dashboard - Tổng quan thống kê với các biểu đồ
        /// Nếu là Manager, chỉ hiển thị learning paths do manager đó tạo
        /// Nếu là Admin, hiển thị tất cả learning paths
        /// </summary>
        [HttpGet("statistics")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<StatisticsDashboardDto>> GetStatisticsDashboard()
        {
            try
            {
                // Lấy userId từ JWT token
                int? managerUserId = null;
                if (User.Identity?.IsAuthenticated == true)
                {
                    var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                    if (!string.IsNullOrEmpty(userIdClaim) && int.TryParse(userIdClaim, out int parsedUserId))
                    {
                        // Nếu là Manager (không phải Admin), chỉ lấy learning paths của manager đó
                        if (User.IsInRole("Manager") && !User.IsInRole("Admin"))
                        {
                            managerUserId = parsedUserId;
                        }
                        // Nếu là Admin, managerUserId = null để lấy tất cả
                    }
                }

                var dashboard = await _dashboardService.GetStatisticsDashboardAsync(managerUserId);
                return Ok(dashboard);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi khi lấy dữ liệu statistics dashboard", error = ex.Message });
            }
        }

        /// <summary>
        /// Get monthly enrollment stats - Số người tham gia mới theo từng tháng
        /// </summary>
        /// <param name="year">Năm cần lấy (optional, nếu không có thì lấy 12 tháng gần nhất)</param>
        [HttpGet("monthly-enrollment-stats")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<MonthlyEnrollmentStatsResponse>> GetMonthlyEnrollmentStats([FromQuery] int? year = null)
        {
            try
            {
                var stats = await _dashboardService.GetMonthlyEnrollmentStatsAsync(year);
                return Ok(stats);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi khi lấy dữ liệu monthly enrollment stats", error = ex.Message });
            }
        }

        /// <summary>
        /// Get monthly user stats - Số user mới được tạo theo từng tháng
        /// </summary>
        /// <param name="year">Năm cần lấy (optional, nếu không có thì lấy 12 tháng gần nhất)</param>
        [HttpGet("monthly-user-stats")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<MonthlyUserStatsResponse>> GetMonthlyUserStats([FromQuery] int? year = null)
        {
            try
            {
                var stats = await _dashboardService.GetMonthlyUserStatsAsync(year);
                return Ok(stats);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi khi lấy dữ liệu monthly user stats", error = ex.Message });
            }
        }

        /// <summary>
        /// Get course type distribution - Biểu đồ tròn: số courses mỗi loại
        /// </summary>
        [HttpGet("course-type-distribution")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<CourseTypeDistributionResponse>> GetCourseTypeDistribution()
        {
            try
            {
                var distribution = await _dashboardService.GetCourseTypeDistributionAsync();
                return Ok(distribution);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi khi lấy dữ liệu course type distribution", error = ex.Message });
            }
        }

        /// <summary>
        /// Get course status distribution - Biểu đồ tròn: phân bổ trạng thái khóa học (Approved / Pending / Rejected)
        /// </summary>
        [HttpGet("course-status-distribution")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<CourseStatusDistributionResponse>> GetCourseStatusDistribution()
        {
            try
            {
                var distribution = await _dashboardService.GetCourseStatusDistributionAsync();
                return Ok(distribution);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi khi lấy dữ liệu course status distribution", error = ex.Message });
            }
        }

        /// <summary>
        /// Get admin dashboard - Tổng số user, employee, manager, lecturer và biểu đồ theo tháng
        /// </summary>
        /// <param name="year">Năm cần lấy (optional, nếu không có thì lấy 12 tháng gần nhất)</param>
        [HttpGet("admin")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<DashBoardAdminDto>> GetDashBoardAdmin([FromQuery] int? year = null)
        {
            try
            {
                var dashboard = await _dashboardService.GetDashBoardAdminAsync(year);
                return Ok(dashboard);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi khi lấy dữ liệu dashboard admin", error = ex.Message });
            }
        }

        ///// <summary>
        ///// Get user enrollments
        ///// </summary>
        //[HttpGet("user-enrollments")]
        //[Authorize(Roles = "Admin,Manager")]
        //public async Task<ActionResult<List<UserEnrollmentDetailsDto>>> GetUserEnrollments()
        //{
        //    try
        //    {
        //        var userEnrollments = await _dashboardService.GetUserEnrollmentsAsync();
        //        return Ok(userEnrollments);
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, new { message = "Lỗi khi lấy dữ liệu enrollments theo user", error = ex.Message });
        //    }
        //}

        /// <summary>
        /// Get user table
        /// </summary>
        //[HttpGet("user-table")]
        //[Authorize(Roles = "Admin,Manager")]
        //public async Task<ActionResult<UserTableListDto>> GetUserTable(
        //    [FromQuery] int pageNumber = 1, 
        //    [FromQuery] int pageSize = 10,
        //    [FromQuery] string? searchTerm = null,
        //    [FromQuery] string? roleFilter = null,
        //    [FromQuery] string? statusFilter = null)
        //{
        //    try
        //    {
        //        var userTable = await _dashboardService.GetUserTableAsync(pageNumber, pageSize, searchTerm, roleFilter, statusFilter);
        //        return Ok(userTable);
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, new { message = "Lỗi khi lấy dữ liệu bảng người dùng", error = ex.Message });
        //    }
        //}

        /// <summary>
        /// Debug endpoint để kiểm tra users và roles
        /// </summary>
        /// <returns>Thông tin debug</returns>
        //[HttpGet("debug")]
        //public async Task<ActionResult> GetDebugInfo()
        //{
        //    try
        //    {
        //        var debugInfo = await _dashboardService.GetDebugInfoAsync();
        //        return Ok(debugInfo);
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, new { message = "Lỗi khi lấy debug info", error = ex.Message });
        //    }
        //}
    }
}
