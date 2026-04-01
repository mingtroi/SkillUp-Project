using SkillUp.Application.DTOs;

namespace SkillUp.Application.Services
{
    public interface IUserService
    {
        Task<IEnumerable<UserDto>> GetAllUsersAsync();
        Task<IEnumerable<UserDto>> GetActiveUsersAsyncForManager();
        Task<UserDto?> GetUserByIdAsync(int id);
        Task<UserDto> CreateUserAsync(CreateUserDto createUserDto);
        Task<UserDto?> UpdateUserAsync(int id, UpdateUserDto updateUserDto);
        Task<bool> DeleteUserAsync(int id);
        Task<bool> UserExistsAsync(int id);
        Task<UserDto?> GetUserByEmailAsync(string email);

        Task<UserDto?> UpdateUserRolesAsync(int userId, List<int> roleIds);
        Task<UserDto?> UpdateUserLevelAsync(int userId, int? levelId);
        Task<IEnumerable<UserLevelLookupDto>> GetAvailableLevelsAsync();
        Task<byte[]> GenerateUserImportTemplateAsync();

        // Excel import
        Task<ImportUsersResultDto> ImportUsersFromExcelAsync(Stream fileStream, bool dryRun);

        // User detail statistics
        Task<UserDetailStatisticsDto?> GetUserDetailStatisticsAsync(int userId);
        Task<PagedResult<UserDetailStatisticsDto>> GetAllEmployeeDetailStatisticsAsync(string? searchTerm = null, int page = 1, int pageSize = 20, string? dateFrom = null, string? dateTo = null);
        Task<byte[]> ExportEmployeeDetailStatisticsToExcelAsync(string? searchTerm = null, string? dateFrom = null, string? dateTo = null);

    }
}
