using SkillUp.Application.DTOs;

namespace SkillUp.Application.Services
{
    public interface IDashboardService
    {
        //Task<AdminDashboardDto> GetAdminDashboardAsync();
        //Task<ManagerDashboardDto> GetManagerDashboardAsync(int teamId);
        Task<StatisticsDashboardDto> GetStatisticsDashboardAsync(int? managerUserId = null);
        Task<MonthlyEnrollmentStatsResponse> GetMonthlyEnrollmentStatsAsync(int? year = null);
        Task<MonthlyUserStatsResponse> GetMonthlyUserStatsAsync(int? year = null);
        Task<CourseTypeDistributionResponse> GetCourseTypeDistributionAsync();
        Task<CourseStatusDistributionResponse> GetCourseStatusDistributionAsync();
        Task<DashBoardAdminDto> GetDashBoardAdminAsync(int? year = null);
        //Task<List<UserEnrollmentDetailsDto>> GetUserEnrollmentsAsync();
        //Task<UserTableListDto> GetUserTableAsync(int pageNumber, int pageSize, string? searchTerm, string? roleFilter, string? statusFilter);
        //Task<object> GetDebugInfoAsync();
    }
}
