using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SkillUp.Application.DTOs;
using SkillUp.Application.Interfaces;
using SkillUp.Application.Exceptions;
using SkillUp.Domain.Entities;

namespace SkillUp.Application.Services
{
    public class LearningPathItemService : ILearningPathItemService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public LearningPathItemService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<IEnumerable<LearningPathItemResponse>> GetLearningPathItemsAsync(int learningPathId, string order = "asc", int? userId = null)
        {
            // Verify learning path exists and is not deleted
            var learningPathExists = await _unitOfWork.LearningPaths.Include(lp => lp.Creator)
                .AnyAsync(lp => lp.LearningPathId == learningPathId && !lp.IsDeleted);

            if (!learningPathExists)
                throw new NotFoundException("Learning path not found or has been deleted", "LearningPath", learningPathId);

            var query = _unitOfWork.LearningPathItems.Include(lpi => lpi.Course)
                .Where(lpi => lpi.LearningPathId == learningPathId);

            if (order.ToLower() == "desc")
            {
                query = query.OrderByDescending(lpi => lpi.OrderIndex);
            }
            else
            {
                query = query.OrderBy(lpi => lpi.OrderIndex);
            }

            var items = await query.ToListAsync();
            var result = _mapper.Map<List<LearningPathItemResponse>>(items);

            // Populate progress nếu có userId
            if (userId.HasValue)
            {
                var courseIds = items.Select(i => i.CourseId).ToList();
                
                // Query LearningProgress
                var progressDict = await _unitOfWork.LearningProgresses
                    .GetQueryable()
                    .Where(lp => courseIds.Contains(lp.CourseId) && lp.UserId == userId.Value && !lp.IsDeleted)
                    .ToDictionaryAsync(lp => lp.CourseId, lp => lp);

                // Query Enrollment
                var enrollmentDict = await _unitOfWork.Enrollments
                    .GetQueryable()
                    .Where(e => courseIds.Contains(e.CourseId) && e.UserId == userId.Value && !e.IsDeleted)
                    .ToDictionaryAsync(e => e.CourseId, e => e);

                // Query Quizzes for each course
                var quizDict = await _unitOfWork.Quizzes
                    .GetQueryable()
                    .Where(q => courseIds.Contains(q.CourseId) && !q.IsDeleted)
                    .GroupBy(q => q.CourseId)
                    .ToDictionaryAsync(g => g.Key, g => g.ToList());

                // Query QuizAttempts for user
                var quizIds = quizDict.Values.SelectMany(ql => ql.Select(q => q.QuizId)).ToList();
                var attemptsList = await _unitOfWork.QuizAttempts
                    .GetQueryable()
                    .Where(a => quizIds.Contains(a.QuizId) && a.UserId == userId.Value && a.SubmittedAt.HasValue)
                    .ToListAsync();
                var attemptsDict = attemptsList.GroupBy(a => a.QuizId).ToDictionary(g => g.Key, g => g.ToList());

                var now = DateTime.UtcNow.AddHours(7);

                foreach (var item in result)
                {
                    // Check Enrollment trước (deadline, failed)
                    if (enrollmentDict.TryGetValue(item.CourseId, out var enrollment))
                    {
                        // Check deadline
                        if (enrollment.Deadline.HasValue && now > enrollment.Deadline.Value && 
                            enrollment.Status != "Completed")
                        {
                            item.ProgressPct = enrollment.ProgressPct;
                            item.EnrollmentStatus = "Failed";
                            continue;
                        }

                        // Enrollment.Status = "Failed"
                        if (enrollment.Status == "Failed")
                        {
                            item.ProgressPct = enrollment.ProgressPct;
                            item.EnrollmentStatus = "Failed";
                            continue;
                        }
                    }

                    // Check LearningProgress
                    if (progressDict.TryGetValue(item.CourseId, out var progress))
                    {
                        item.ProgressPct = progress.ProgressPct;
                        
                        // Nếu status đã là Failed hoặc Completed → giữ nguyên
                        if (progress.Status == "Failed" || progress.Status == "Completed")
                        {
                            item.EnrollmentStatus = progress.Status;
                            continue;
                        }

                        // Check quiz real-time nếu course có quiz
                        if (quizDict.TryGetValue(item.CourseId, out var quizzes) && quizzes.Any())
                        {
                            // Kiểm tra từng quiz trong course
                            bool hasPassedAllQuizzes = true;
                            bool hasFailedAnyQuiz = false;

                            foreach (var quiz in quizzes)
                            {
                                var attempts = attemptsDict.GetValueOrDefault(quiz.QuizId) ?? new List<Domain.Entities.QuizAttempt>();
                                var passedAttempt = attempts.Any(a => a.Passed == true);
                                var attemptCount = attempts.Count;
                                var reachedLimit = attemptCount >= quiz.AttemptLimit;

                                if (passedAttempt)
                                {
                                    // Quiz này đã pass → OK
                                    continue;
                                }
                                else if (reachedLimit)
                                {
                                    // Hết attempts + chưa pass → Failed
                                    hasFailedAnyQuiz = true;
                                    break;
                                }
                                else
                                {
                                    // Chưa pass + còn attempts → chưa hoàn thành
                                    hasPassedAllQuizzes = false;
                                }
                            }

                            if (hasFailedAnyQuiz)
                            {
                                item.EnrollmentStatus = "Failed";
                            }
                            else if (hasPassedAllQuizzes && progress.ProgressPct >= 100)
                            {
                                item.EnrollmentStatus = "Completed";
                            }
                            else
                            {
                                item.EnrollmentStatus = "InProgress";
                            }
                        }
                        else
                        {
                            // Course không có quiz → dựa vào progressPct
                            if (progress.ProgressPct >= 100)
                            {
                                item.EnrollmentStatus = "Completed";
                            }
                            else if (progress.ProgressPct > 0)
                            {
                                item.EnrollmentStatus = "InProgress";
                            }
                            else
                            {
                                item.EnrollmentStatus = "NotStarted";
                            }
                        }
                    }
                    else
                    {
                        item.ProgressPct = 0;
                        item.EnrollmentStatus = "NotStarted";
                    }
                }
            }

            return result;
        }

        public async Task<LearningPathItemResponse> CreateLearningPathItemAsync(int learningPathId, CreateLearningPathItemDto dto)
        {
            // Verify learning path exists and is not deleted
            var learningPath = await _unitOfWork.LearningPaths
                .Include(lp => lp.Creator)
                .Include(lp => lp.TargetLevelLookup)
                .FirstOrDefaultAsync(lp => lp.LearningPathId == learningPathId && !lp.IsDeleted);

            if (learningPath == null)
                throw new Exceptions.NotFoundException("Learning path not found or has been deleted", "LearningPath", learningPathId);

            // Verify course exists and is not deleted
            var course = await _unitOfWork.Courses
                .Include(c => c.Creator)
                .Include(c => c.TargetLevelLookup)
                .FirstOrDefaultAsync(c => c.CourseId == dto.CourseId && !c.IsDeleted);

            if (course == null)
                throw new Exceptions.NotFoundException("Course not found or has been deleted", "Course", dto.CourseId);

            // Validate: Course level must be <= Learning Path level
            if (learningPath.LevelId.HasValue && course.TargetLevelId.HasValue)
            {
                if (course.TargetLevelId.Value > learningPath.LevelId.Value)
                {
                    var courseLevelName = course.TargetLevelLookup?.Name ?? course.TargetLevel ?? "Unknown";
                    var learningPathLevelName = learningPath.TargetLevelLookup?.Name ?? learningPath.Level ?? "Unknown";
                    
                    throw new InvalidOperationException(
                        $"Cannot add course with level '{courseLevelName}' to learning path with level '{learningPathLevelName}'. " +
                        $"Course level must be equal or lower than learning path level."
                    );
                }
            }

            // Get all existing OrderIndex values in this learning path
            var existingItems = await _unitOfWork.LearningPathItems
                .GetQueryable()
                .Where(lpi => lpi.LearningPathId == learningPathId)
                .Select(lpi => lpi.OrderIndex)
                .ToListAsync();
            
            var existingOrderIndexes = existingItems.ToHashSet();
            
            // Auto-calculate OrderIndex if not provided (OrderIndex = 0) or if conflict
            int orderIndex = dto.OrderIndex;
            if (orderIndex <= 0 || existingOrderIndexes.Contains(orderIndex))
            {
                // Lấy OrderIndex lớn nhất trong learning path và +1
                orderIndex = existingOrderIndexes.Any() ? existingOrderIndexes.Max() + 1 : 1;
            }

            var learningPathItem = _mapper.Map<LearningPathItem>(dto);
            learningPathItem.LearningPathId = learningPathId;
            learningPathItem.OrderIndex = orderIndex; // Set calculated OrderIndex

            await _unitOfWork.LearningPathItems.AddAsync(learningPathItem);
            await _unitOfWork.SaveChangesAsync();

            // Note: Duration tự động tính trong response, không cần recalculate

            // Reload with course info
            var createdItem = await _unitOfWork.LearningPathItems.Include(lpi => lpi.Course)
                .FirstAsync(lpi => lpi.Id == learningPathItem.Id);

            return _mapper.Map<LearningPathItemResponse>(createdItem);
        }

        public async Task<LearningPathItemResponse?> UpdateLearningPathItemAsync(int id, UpdateLearningPathItemDto dto)
        {
            var learningPathItem = await _unitOfWork.LearningPathItems.Include(lpi => lpi.LearningPath)
                .FirstOrDefaultAsync(lpi => lpi.Id == id);

            if (learningPathItem == null)
                return null;

            // Verify learning path is not deleted
            if (learningPathItem.LearningPath.IsDeleted)
                throw new InvalidOperationException("Cannot update item in a deleted learning path");

            // If updating OrderIndex, check for duplicates
            if (dto.OrderIndex.HasValue && dto.OrderIndex.Value != learningPathItem.OrderIndex)
            {
                var existingItem = await _unitOfWork.LearningPathItems.Include(lpi => lpi.Course)
                    .FirstOrDefaultAsync(lpi => lpi.LearningPathId == learningPathItem.LearningPathId 
                        && lpi.OrderIndex == dto.OrderIndex.Value 
                        && lpi.Id != id);

                if (existingItem != null)
                    throw new ConflictException("An item with this order index already exists in this learning path", "OrderIndex", dto.OrderIndex.Value);
            }

            _mapper.Map(dto, learningPathItem);

            await _unitOfWork.SaveChangesAsync();

            // Reload with course info
            var updatedItem = await _unitOfWork.LearningPathItems.Include(lpi => lpi.Course)
                .FirstAsync(lpi => lpi.Id == id);

            return _mapper.Map<LearningPathItemResponse>(updatedItem);
        }

        public async Task<bool> ReorderLearningPathItemAsync(int id, ReorderLearningPathItemDto dto)
        {
            await _unitOfWork.BeginTransactionAsync();
            try
            {
                var learningPathItem = await _unitOfWork.LearningPathItems.Include(lpi => lpi.LearningPath)
                    .FirstOrDefaultAsync(lpi => lpi.Id == id);

                if (learningPathItem == null)
                    return false;

                // Verify learning path is not deleted
                if (learningPathItem.LearningPath.IsDeleted)
                    throw new InvalidOperationException("Cannot reorder item in a deleted learning path");

                var oldOrderIndex = learningPathItem.OrderIndex;
                
                // Validate và convert OrderIndex: nếu frontend gửi 0-based index, convert sang 1-based
                // OrderIndex phải >= 0 (cho phép 0 để convert sang 1)
                if (dto.OrderIndex < 0)
                {
                    throw new InvalidOperationException("OrderIndex không được nhỏ hơn 0");
                }
                
                // Convert từ 0-based index sang 1-based OrderIndex nếu cần
                // Nếu OrderIndex = 0, có thể frontend đang dùng 0-based index, convert sang 1
                var newOrderIndex = dto.OrderIndex == 0 ? 1 : dto.OrderIndex;
                
                // Validate OrderIndex cuối cùng phải >= 1
                if (newOrderIndex < 1)
                {
                    throw new InvalidOperationException("OrderIndex phải lớn hơn hoặc bằng 1 khi reorder");
                }

                if (oldOrderIndex == newOrderIndex)
                    return true; // No change needed

                // Bước 1: Đặt OrderIndex của item hiện tại thành giá trị tạm thời (âm) để tránh conflict khi shift
                // Sử dụng giá trị âm lớn để đảm bảo không trùng với OrderIndex thực tế
                var tempOrderIndex = -1000000;
                learningPathItem.OrderIndex = tempOrderIndex;
                await _unitOfWork.SaveChangesAsync(); // Save để commit giá trị tạm thời

                // Bước 2: Shift các items khác để tạo chỗ trống cho OrderIndex mới
                if (oldOrderIndex < newOrderIndex)
                {
                    // Moving down: shift items between old and new position up (giảm OrderIndex)
                    var itemsToShift = await _unitOfWork.LearningPathItems.Include(lpi => lpi.Course)
                        .Where(lpi => lpi.LearningPathId == learningPathItem.LearningPathId 
                            && lpi.OrderIndex > oldOrderIndex 
                            && lpi.OrderIndex <= newOrderIndex 
                            && lpi.Id != id)
                        .ToListAsync();

                    foreach (var item in itemsToShift)
                    {
                        item.OrderIndex--;
                    }
                }
                else
                {
                    // Moving up: shift items between new and old position down (tăng OrderIndex)
                    var itemsToShift = await _unitOfWork.LearningPathItems.Include(lpi => lpi.Course)
                        .Where(lpi => lpi.LearningPathId == learningPathItem.LearningPathId 
                            && lpi.OrderIndex >= newOrderIndex 
                            && lpi.OrderIndex < oldOrderIndex 
                            && lpi.Id != id)
                        .ToListAsync();

                    foreach (var item in itemsToShift)
                    {
                        item.OrderIndex++;
                    }
                }

                // Bước 3: Set OrderIndex mới cho item hiện tại (sau khi đã shift các items khác)
                learningPathItem.OrderIndex = newOrderIndex;

                await _unitOfWork.SaveChangesAsync();
                await _unitOfWork.CommitTransactionAsync();
                return true;
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        public async Task<bool> DeleteLearningPathItemAsync(int id)
        {
            var learningPathItem = await _unitOfWork.LearningPathItems.Include(lpi => lpi.Course)
                .FirstOrDefaultAsync(lpi => lpi.Id == id);

            if (learningPathItem == null)
                return false;

            var learningPathId = learningPathItem.LearningPathId;

            await _unitOfWork.LearningPathItems.DeleteAsync(learningPathItem);
            await _unitOfWork.SaveChangesAsync();

            // Note: Duration tự động tính trong response, không cần recalculate

            return true;
        }

    }
}
