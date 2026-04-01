using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SkillUp.Application.DTOs;
using SkillUp.Application.Interfaces;
using SkillUp.Domain.Entities;

namespace SkillUp.Application.Services
{
    public class FeedbackService : IFeedbackService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILogger<FeedbackService> _logger;

        public FeedbackService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<FeedbackService> logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
        }

        //laays ds feedback co phan trang, tim kiem, loc theo khoa hoc
        public async Task<PagedResult<FeedbackDto>> GetFeedbacksAsync(
    int page = 1, int pageSize = 10, string? search = null, int? courseId = null)
        {

            // query feedback, lấy thêm cả user, course và comments (không lấy comment đã xóa)
            var query = _unitOfWork.Feedbacks
                .Include(f => f.User) // lấy user cho feedback
                .Include(f => f.Course) // lấy course cho feedback
                .Include(f => f.Comments.Where(c => !c.IsDeleted)) // lấy comment không bị xóa
                    .ThenInclude(c => c.User) // lấy user cho comment
                .Where(f => !f.IsDeleted); // chỉ lấy feedback không bị xóa

            // Apply search filter
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(f => f.Title.Contains(search)
                                      || f.Content.Contains(search));
            }

            // Apply course filter
            // kiểm tra nếu có courseId thì lọc theo courseId
            if (courseId.HasValue)
            {
                query = query.Where(f => f.CourseId == courseId.Value);
            }

            // Count after filters
            // đếm tổng số feedback sau khi lọc
            var totalCount = await query.CountAsync();

            // Main ordering + pagination
            // sắp xếp theo ngày tạo giảm dần và phân trang
            var feedbacks = await query
                .OrderByDescending(f => f.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var feedbackDtos = _mapper.Map<List<FeedbackDto>>(feedbacks);

            return new PagedResult<FeedbackDto>
            {
                Items = feedbackDtos,
                Total = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }


        public async Task<FeedbackDto?> GetFeedbackByIdAsync(int feedbackId)
        {
            var feedback = await _unitOfWork.Feedbacks
                .Include(f => f.User)
                .Include(f => f.Course)
                .Include(f => f.Comments.Where(c => !c.IsDeleted))
                    .ThenInclude(c => c.User)
                .FirstOrDefaultAsync(f => f.FeedbackId == feedbackId && !f.IsDeleted);

            if (feedback == null)
                return null;

            return _mapper.Map<FeedbackDto>(feedback);
        }

        public async Task<FeedbackDto?> CreateFeedbackAsync(CreateFeedbackDto createFeedbackDto, int userId)
        {
            try
            {
                // kiểm tra xem course có tồn tại hay không bằng cách lấy course theo id
                var course = await _unitOfWork.Courses.GetByIdAsync(createFeedbackDto.CourseId);
                if (course == null)
                {
                    _logger.LogWarning("Course with ID {CourseId} not found", createFeedbackDto.CourseId);
                    return null;
                }

                // kiểm tra xem user có tồn tại hay không, lấy user theo id đã được truyền vào ở đầu
                var user = await _unitOfWork.Users.GetByIdAsync(userId);
                if (user == null)
                {
                    _logger.LogWarning("User with ID {UserId} not found", userId);
                    return null;
                }

                // tạo feedback mới
                var feedback = new Feedback
                {
                    //Title = createFeedbackDto.Title,
                    Content = createFeedbackDto.Content,
                    UserId = userId,
                    CourseId = createFeedbackDto.CourseId,
                    CreatedAt = DateTime.UtcNow.AddHours(7)
                };
                // add feedback mới với các trường được tạo ở trên
                await _unitOfWork.Feedbacks.AddAsync(feedback);
                // save change lại
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Feedback created successfully with ID {FeedbackId}", feedback.FeedbackId);
                return await GetFeedbackByIdAsync(feedback.FeedbackId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating feedback for user {UserId}", userId);
                throw;
            }
        }

        public async Task<FeedbackDto?> UpdateFeedbackAsync(int feedbackId, UpdateFeedbackDto updateFeedbackDto, int userId)
        {
            var feedback = await _unitOfWork.Feedbacks
                .FirstOrDefaultAsync(f => f.FeedbackId == feedbackId && !f.IsDeleted);

            if (feedback == null)
                return null;

            // Check if user is the owner of the feedback
            if (feedback.UserId != userId)
                return null;

            // Update only provided fields
            if (!string.IsNullOrEmpty(updateFeedbackDto.Title))
                feedback.Title = updateFeedbackDto.Title;

            if (!string.IsNullOrEmpty(updateFeedbackDto.Content))
                feedback.Content = updateFeedbackDto.Content;

            feedback.UpdatedAt = DateTime.UtcNow.AddHours(7);

            await _unitOfWork.SaveChangesAsync();

            return await GetFeedbackByIdAsync(feedbackId);
        }

        //hàm xóa feedback (soft delete)
        public async Task<bool> DeleteFeedbackAsync(int feedbackId, int userId)
        {
            var feedback = await _unitOfWork.Feedbacks
                .FirstOrDefaultAsync(f => f.FeedbackId == feedbackId && !f.IsDeleted);

            if (feedback == null)
                return false;

            // Check if user is the owner of the feedback
            if (feedback.UserId != userId)
                return false;

            feedback.IsDeleted = true;
            feedback.UpdatedAt = DateTime.UtcNow.AddHours(7);

            // Also soft delete all comments
            var comments = await _unitOfWork.Comments
                .FindAsync(c => c.FeedbackId == feedbackId && !c.IsDeleted);

            foreach (var comment in comments)
            {
                comment.IsDeleted = true;
                comment.UpdatedAt = DateTime.UtcNow.AddHours(7);
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RestoreFeedbackAsync(int feedbackId, int userId)
        {
            var feedback = await _unitOfWork.Feedbacks
                .FirstOrDefaultAsync(f => f.FeedbackId == feedbackId && f.IsDeleted);

            if (feedback == null)
                return false;

            // Check if user is the owner of the feedback
            if (feedback.UserId != userId)
                return false;

            feedback.IsDeleted = false;
            feedback.UpdatedAt = DateTime.UtcNow.AddHours(7);   

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<List<FeedbackDto>> GetFeedbacksByCourseIdAsync(int courseId)
        {
            var feedbacks = await _unitOfWork.Feedbacks
                .Include(f => f.User)
                .Include(f => f.Course)
                .Include(f => f.Comments.Where(c => !c.IsDeleted))
                    .ThenInclude(c => c.User)
                .Where(f => f.CourseId == courseId && !f.IsDeleted)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();

            return _mapper.Map<List<FeedbackDto>>(feedbacks);
        }

        public async Task<List<FeedbackDto>> GetFeedbacksByUserIdAsync(int userId)
        {
            var feedbacks = await _unitOfWork.Feedbacks
                .Include(f => f.User)
                .Include(f => f.Course)
                .Include(f => f.Comments.Where(c => !c.IsDeleted))
                    .ThenInclude(c => c.User)
                .Where(f => f.UserId == userId && !f.IsDeleted)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();

            return _mapper.Map<List<FeedbackDto>>(feedbacks);
        }
    }
}
