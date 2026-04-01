using SkillUp.Application.DTOs;

namespace SkillUp.Application.Services
{
    public interface ILearningPathEnrollmentService
    {
        Task<LearningPathEnrollmentDto> EnrollAsync(CreateLearningPathEnrollmentDto dto);
        Task<LearningPathEnrollmentDto?> GetAsync(int id);
        Task<IEnumerable<LearningPathEnrollmentDto>> GetByUserAsync(int userId);
        Task<IEnumerable<LearningPathEnrollmentDto>> GetByLearningPathAsync(int learningPathId);
        Task<LearningPathEnrollmentDto?> UpdateAsync(int id, UpdateLearningPathEnrollmentDto dto);
        Task<bool> DeleteAsync(int id); // Xóa thật sự (IsDeleted = true) - dành cho admin
        Task<bool> ToggleActiveAsync(int id, bool isActive); // Tắt/bật enrollment (IsActive) - dành cho unenroll/re-enroll

        // New methods for Manager Dashboard
        Task<LearningPathEnrollmentStatisticsDto> GetStatisticsAsync();
        Task<PagedDetailedEnrollmentsDto> GetAllDetailedEnrollmentsAsync(int page, int pageSize, string? search, string? dateFrom = null, string? dateTo = null);

        // Assignment management methods
        Task<Domain.Entities.User?> GetUserAsync(int userId);
        Task<bool> HasActiveAssignmentsAsync(int userId);
        Task SyncHasActiveAssignmentAsync(int userId);
        Task<bool> IsLearningPathCompletedAsync(int userId, int learningPathId);
        Task CheckAndUpdateLearningPathStatusAsync(int userId, int learningPathId);
        Task CheckAndUpdateAssignmentStatusAsync(int userId);
        Task OnCourseCompletedAsync(int userId, int courseId);

        // Export to Excel
        Task<byte[]> ExportToExcelAsync(string? search, string? enrollmentType, string? dateFrom = null, string? dateTo = null);
    }
}


