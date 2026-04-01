using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SkillUp.Application.DTOs;
using SkillUp.Application.Interfaces;
using SkillUp.Domain.Entities;

namespace SkillUp.Application.Services
{
    public class CommentService : ICommentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILogger<CommentService> _logger;

        public CommentService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<CommentService> logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<List<CommentDto>> GetCommentsByFeedbackIdAsync(int feedbackId)
        {
            var comments = await _unitOfWork.Comments
                .Include(c => c.User)
                .Where(c => c.FeedbackId == feedbackId && !c.IsDeleted)
                .OrderBy(c => c.CreatedAt)
                .ToListAsync();

            return _mapper.Map<List<CommentDto>>(comments);
        }

        public async Task<CommentDto?> GetCommentByIdAsync(int commentId)
        {
            var comment = await _unitOfWork.Comments
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.CommentId == commentId && !c.IsDeleted);

            if (comment == null)
                return null;

            return _mapper.Map<CommentDto>(comment);
        }

        public async Task<CommentDto?> CreateCommentAsync(CreateCommentDto createCommentDto, int userId)
        {
            try
            {
                // kiểm tra xem cái feedback mà định comment vào có tồn tại hay không
                var feedback = await _unitOfWork.Feedbacks
                    .FirstOrDefaultAsync(f => f.FeedbackId == createCommentDto.FeedbackId && !f.IsDeleted);
                if (feedback == null)
                {
                    _logger.LogWarning("Feedback with ID {FeedbackId} not found", createCommentDto.FeedbackId);
                    return null;
                }

                // kiểm tra user có tồn tại hay không bằng cách truyền userId vào
                var user = await _unitOfWork.Users.GetByIdAsync(userId);
                if (user == null)
                {
                    _logger.LogWarning("User with ID {UserId} not found", userId);
                    return null;
                }

                // tạo comment mới
                var comment = new Comment
                {
                    FeedbackId = createCommentDto.FeedbackId,
                    UserId = userId,
                    CommentText = createCommentDto.CommentText,
                    CreatedAt = DateTime.UtcNow.AddHours(7)
                };

                // add comment mới vào trong database
                await _unitOfWork.Comments.AddAsync(comment);
                // save change cái comment đó lại vào database
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Comment created successfully with ID {CommentId}", comment.CommentId);
                return await GetCommentByIdAsync(comment.CommentId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating comment for user {UserId}", userId);
                throw;
            }
        }

        public async Task<CommentDto?> UpdateCommentAsync(int commentId, UpdateCommentDto updateCommentDto, int userId)
        {
            var comment = await _unitOfWork.Comments
                .FirstOrDefaultAsync(c => c.CommentId == commentId && !c.IsDeleted);

            if (comment == null)
                return null;

            // Check if user is the owner of the comment
            if (comment.UserId != userId)
                return null;

            // Update only provided fields
            if (!string.IsNullOrEmpty(updateCommentDto.CommentText))
                comment.CommentText = updateCommentDto.CommentText;

            comment.UpdatedAt = DateTime.UtcNow.AddHours(7);

            await _unitOfWork.SaveChangesAsync();

            return await GetCommentByIdAsync(commentId);
        }


        // method xóa comment
        public async Task<bool> DeleteCommentAsync(int commentId, int userId)
        {
            // lấy comment theo commentId và kiểm tra xem comment đó có bị xóa hay không
            var comment = await _unitOfWork.Comments
                .FirstOrDefaultAsync(c => c.CommentId == commentId && !c.IsDeleted);

            if (comment == null)
                return false;

            // kiểm tra xem user có phải là chủ sở hữu của comment không
            // nếu không thì return lại luôn
            if (comment.UserId != userId)
                return false;
            // đúng thì thực hiện xóa comment bằng cách đánh dấu IsDeleted là true
            comment.IsDeleted = true;
            comment.UpdatedAt = DateTime.UtcNow.AddHours(7);

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RestoreCommentAsync(int commentId, int userId)
        {
            var comment = await _unitOfWork.Comments
                .FirstOrDefaultAsync(c => c.CommentId == commentId && c.IsDeleted);

            if (comment == null)
                return false;

            // Check if user is the owner of the comment
            if (comment.UserId != userId)
                return false;

            comment.IsDeleted = false;
            comment.UpdatedAt = DateTime.UtcNow.AddHours(7);

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<List<CommentDto>> GetCommentsByUserIdAsync(int userId)
        {
            var comments = await _unitOfWork.Comments
                .Include(c => c.User)
                .Include(c => c.Feedback)
                .Where(c => c.UserId == userId && !c.IsDeleted)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return _mapper.Map<List<CommentDto>>(comments);
        }
    }
}
