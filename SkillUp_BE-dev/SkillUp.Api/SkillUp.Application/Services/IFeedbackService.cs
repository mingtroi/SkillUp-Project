using SkillUp.Application.DTOs;

namespace SkillUp.Application.Services
{
    public interface IFeedbackService
    {
        // Feedback CRUD operations
        Task<PagedResult<FeedbackDto>> GetFeedbacksAsync(int page = 1, int pageSize = 10, string? search = null, int? courseId = null);
        Task<FeedbackDto?> GetFeedbackByIdAsync(int feedbackId);
        Task<FeedbackDto?> CreateFeedbackAsync(CreateFeedbackDto createFeedbackDto, int userId);
        Task<FeedbackDto?> UpdateFeedbackAsync(int feedbackId, UpdateFeedbackDto updateFeedbackDto, int userId);
        Task<bool> DeleteFeedbackAsync(int feedbackId, int userId);
        Task<bool> RestoreFeedbackAsync(int feedbackId, int userId);
        
        // Get feedbacks by course
        Task<List<FeedbackDto>> GetFeedbacksByCourseIdAsync(int courseId);
        
        // Get feedbacks by user
        Task<List<FeedbackDto>> GetFeedbacksByUserIdAsync(int userId);
    }
}
