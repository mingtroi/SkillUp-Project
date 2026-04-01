using SkillUp.Application.DTOs;

namespace SkillUp.Application.Services
{
    public interface ILookupService
    {
        Task<IEnumerable<CourseTypeLookupDto>> GetCourseTypesAsync(bool includeInactive = false);
        Task<CourseTypeLookupDto?> GetCourseTypeByIdAsync(int id);
        Task<CourseTypeLookupDto> CreateCourseTypeAsync(CreateCourseTypeLookupDto dto);
        Task<CourseTypeLookupDto?> UpdateCourseTypeAsync(int id, UpdateCourseTypeLookupDto dto);
        Task<bool> SoftDeleteCourseTypeAsync(int id);
        Task<CourseTypeLookupDto?> ToggleCourseTypeActiveAsync(int id, bool isActive);

        Task<IEnumerable<UserLevelLookupDto>> GetUserLevelsAsync(bool includeInactive = false);
        Task<UserLevelLookupDto?> GetUserLevelByIdAsync(int id);
        Task<UserLevelLookupDto> CreateUserLevelAsync(CreateUserLevelLookupDto dto);
        Task<UserLevelLookupDto?> UpdateUserLevelAsync(int id, UpdateUserLevelLookupDto dto);
        Task<bool> SoftDeleteUserLevelAsync(int id);
        Task<UserLevelLookupDto?> ToggleUserLevelActiveAsync(int id, bool isActive);
    }
}

