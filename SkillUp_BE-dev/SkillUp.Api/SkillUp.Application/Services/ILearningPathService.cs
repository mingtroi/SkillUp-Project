using SkillUp.Application.DTOs;

namespace SkillUp.Application.Services
{
    public interface ILearningPathService
    {
        Task<PagedResult<LearningPathResponse>> GetLearningPathsAsync(string? searchQuery = null, int page = 1, int pageSize = 20, string? sortBy = "learningPathId", string? sortOrder = "asc");
        Task<LearningPathResponse?> GetLearningPathByIdAsync(int id);
        Task<LearningPathResponse> CreateLearningPathAsync(CreateLearningPathDto dto, int createdBy);
        Task<LearningPathResponse?> UpdateLearningPathAsync(int id, UpdateLearningPathDto dto);
        Task<bool> UpdateStatusAsync(int id, string status);
        Task<bool> DeleteLearningPathAsync(int id);
        Task<bool> RestoreLearningPathAsync(int id);
    }

    public interface ILearningPathItemService
    {
        Task<IEnumerable<LearningPathItemResponse>> GetLearningPathItemsAsync(int learningPathId, string order = "asc", int? userId = null);
        Task<LearningPathItemResponse> CreateLearningPathItemAsync(int learningPathId, CreateLearningPathItemDto dto);
        Task<LearningPathItemResponse?> UpdateLearningPathItemAsync(int id, UpdateLearningPathItemDto dto);
        Task<bool> ReorderLearningPathItemAsync(int id, ReorderLearningPathItemDto dto);
        Task<bool> DeleteLearningPathItemAsync(int id);
    }
}
