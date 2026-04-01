using SkillUp.Application.DTOs;

namespace SkillUp.Application.Services
{
    public interface ICommentService
    {
        // Comment CRUD operations
        Task<List<CommentDto>> GetCommentsByFeedbackIdAsync(int feedbackId);
        Task<CommentDto?> GetCommentByIdAsync(int commentId);
        Task<CommentDto?> CreateCommentAsync(CreateCommentDto createCommentDto, int userId);
        Task<CommentDto?> UpdateCommentAsync(int commentId, UpdateCommentDto updateCommentDto, int userId);
        Task<bool> DeleteCommentAsync(int commentId, int userId);
        Task<bool> RestoreCommentAsync(int commentId, int userId);
        
        // Get comments by user
        Task<List<CommentDto>> GetCommentsByUserIdAsync(int userId);
    }
}
