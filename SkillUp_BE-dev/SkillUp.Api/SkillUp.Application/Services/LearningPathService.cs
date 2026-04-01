using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SkillUp.Application.DTOs;
using SkillUp.Application.Interfaces;
using SkillUp.Domain.Entities;

namespace SkillUp.Application.Services
{
    public class LearningPathService : ILearningPathService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public LearningPathService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<PagedResult<LearningPathResponse>> GetLearningPathsAsync(string? searchQuery = null, int page = 1, int pageSize = 20, string? sortBy = "learningPathId", string? sortOrder = "asc")
        {
            var query = _unitOfWork.LearningPaths
                .Include(lp => lp.Creator)
                .Include(lp => lp.TargetLevelLookup) // Include level lookup
                .Include(lp => lp.LearningPathItems) // Include items for CourseCount
                .Where(lp => !lp.IsDeleted);

            if (!string.IsNullOrEmpty(searchQuery))
            {
                query = query.Where(lp => lp.Name.Contains(searchQuery));
            }

            // Apply sorting
            query = ApplySorting(query, sortBy, sortOrder);

            var totalCount = await query.CountAsync();
            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var response = _mapper.Map<IEnumerable<LearningPathResponse>>(items).ToList();

            // Populate additional fields for each learning path
            foreach (var item in response)
            {
                var learningPath = items.First(lp => lp.LearningPathId == item.LearningPathId);

                // EnrollmentCount (old field - keep for backward compatibility)
                var enrollmentCount = await _unitOfWork.LearningPathEnrollments
                    .CountAsync(e => e.LearningPathId == item.LearningPathId && !e.IsDeleted);
                item.EnrollmentCount = enrollmentCount;

                // New fields for Manager Dashboard
                item.Category = null; // Always null - FE will show "N/A"
                item.TotalEnrolledUsers = enrollmentCount; // Same as EnrollmentCount

                // AverageProgress - tính từ LearningProgress của từng enrollment
                var enrollments = await _unitOfWork.LearningPathEnrollments
                    .GetQueryable()
                    .Include(e => e.LearningPath)
                        .ThenInclude(lp => lp.LearningPathItems)
                    .Where(e => e.LearningPathId == item.LearningPathId && !e.IsDeleted)
                    .ToListAsync();

                if (enrollments.Any())
                {
                    // Tính lại progressPct cho từng enrollment từ LearningProgress
                    var progressPctList = new List<decimal>();
                    
                    foreach (var enrollment in enrollments)
                    {
                        var courseIds = enrollment.LearningPath.LearningPathItems
                            .Select(lpi => lpi.CourseId).ToList();
                        
                        if (courseIds.Any())
                        {
                            var progressList = await _unitOfWork.LearningProgresses
                                .GetQueryable()
                                .Where(lp =>
                                    courseIds.Contains(lp.CourseId) &&
                                    lp.UserId == enrollment.UserId &&
                                    !lp.IsDeleted
                                )
                                .ToListAsync();
                            
                            // Tính progressPct cho enrollment này
                            var totalProgress = progressList.Sum(lp => lp.ProgressPct);
                            var enrollmentProgress = courseIds.Count > 0 
                                ? totalProgress / courseIds.Count 
                                : 0;
                            
                            progressPctList.Add(enrollmentProgress);
                        }
                    }
                    
                    item.AverageProgress = progressPctList.Any()
                        ? (decimal?)Math.Round(progressPctList.Average(), 2)
                        : 0;
                }
                else
                {
                    item.AverageProgress = null;
                }

                // Status - mapped from Status enum
                item.Status = learningPath.Status == Domain.Enums.LearningPathStatus.Active ? "Active" : "Inactive";

                // Auto-calculate Duration từ courses (không lấy từ DB)
                item.Duration = await CalculateDurationFromCoursesAsync(item.LearningPathId);
            }

            return new PagedResult<LearningPathResponse>
            {
                Items = response,
                Total = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        private IQueryable<LearningPath> ApplySorting(IQueryable<LearningPath> query, string? sortBy, string? sortOrder)
        {
            var isDescending = sortOrder?.ToLower() == "desc";

            return sortBy?.ToLower() switch
            {
                "name" => isDescending ? query.OrderByDescending(lp => lp.Name) : query.OrderBy(lp => lp.Name),
                "createdat" => isDescending ? query.OrderByDescending(lp => lp.CreatedAt) : query.OrderBy(lp => lp.CreatedAt),
                "updatedat" => isDescending ? query.OrderByDescending(lp => lp.UpdatedAt) : query.OrderBy(lp => lp.UpdatedAt),
                "learningpathid" or _ => isDescending ? query.OrderByDescending(lp => lp.LearningPathId) : query.OrderBy(lp => lp.LearningPathId)
            };
        }

        public async Task<LearningPathResponse?> GetLearningPathByIdAsync(int id)
        {
            var learningPath = await _unitOfWork.LearningPaths
                .Include(lp => lp.Creator)
                .Include(lp => lp.TargetLevelLookup) // Include level lookup
                .Include(lp => lp.LearningPathItems)
                .FirstOrDefaultAsync(lp => lp.LearningPathId == id && !lp.IsDeleted);

            if (learningPath == null)
                return null;

            var response = _mapper.Map<LearningPathResponse>(learningPath);

            // Populate EnrollmentCount
            var enrollmentCount = await _unitOfWork.LearningPathEnrollments
                .CountAsync(e => e.LearningPathId == id && !e.IsDeleted);
            response.EnrollmentCount = enrollmentCount;

            // Auto-calculate Duration từ courses (không lấy từ DB)
            response.Duration = await CalculateDurationFromCoursesAsync(id);

            return response;
        }

        public async Task<LearningPathResponse> CreateLearningPathAsync(CreateLearningPathDto dto, int createdBy)
        {
            // Resolve level from lookup table (giống CourseService)
            var (levelId, levelName) = await ResolveUserLevelAsync(dto.LevelId);

            // Duration: Không nhận từ DTO, sẽ tự động tính từ courses (không lưu trong DB)
            var learningPath = new LearningPath
            {
                Name = dto.Name,
                Description = dto.Description,
                Level = levelName,
                LevelId = levelId,
                // Duration: Không lưu trong DB, tính động trong response
                CreatedBy = createdBy,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.LearningPaths.AddAsync(learningPath);
            await _unitOfWork.SaveChangesAsync();

            // Note: Duration tự động tính trong response, không cần lưu vào DB

            // Reload with creator info
            var createdLearningPath = await _unitOfWork.LearningPaths
                .Include(lp => lp.Creator)
                .Include(lp => lp.TargetLevelLookup)
                .FirstAsync(lp => lp.LearningPathId == learningPath.LearningPathId);

            return _mapper.Map<LearningPathResponse>(createdLearningPath);
        }

        public async Task<LearningPathResponse?> UpdateLearningPathAsync(int id, UpdateLearningPathDto dto)
        {
            var learningPath = await _unitOfWork.LearningPaths
                .Include(lp => lp.Creator)
                .Include(lp => lp.LearningPathItems)
                .FirstOrDefaultAsync(lp => lp.LearningPathId == id && !lp.IsDeleted);

            if (learningPath == null)
                return null;

            // Validation: Learning path must have at least one course when updating
            if (!learningPath.LearningPathItems.Any())
            {
                throw new InvalidOperationException("Learning path must have at least one course");
            }

            // Update basic fields
            if (!string.IsNullOrEmpty(dto.Name))
                learningPath.Name = dto.Name;
            
            if (dto.Description != null)
                learningPath.Description = dto.Description;

            // Update LevelId if provided
            if (dto.LevelId.HasValue)
            {
                var (levelId, levelName) = await ResolveUserLevelAsync(dto.LevelId);
                learningPath.LevelId = levelId;
                learningPath.Level = levelName;
            }

            // Duration: Không nhận từ DTO, tự động tính trong response

            learningPath.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync();

            // Reload with creator info
            var updatedLearningPath = await _unitOfWork.LearningPaths
                .Include(lp => lp.Creator)
                .Include(lp => lp.TargetLevelLookup) // Include level lookup
                .FirstAsync(lp => lp.LearningPathId == id);

            return _mapper.Map<LearningPathResponse>(updatedLearningPath);
        }

        public async Task<bool> DeleteLearningPathAsync(int id)
        {
            var learningPath = await _unitOfWork.LearningPaths.Include(lp => lp.Creator)
                .FirstOrDefaultAsync(lp => lp.LearningPathId == id && !lp.IsDeleted);

            if (learningPath == null)
                return false;

            learningPath.IsDeleted = true;
            learningPath.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateStatusAsync(int id, string status)
        {
            var learningPath = await _unitOfWork.LearningPaths.Include(lp => lp.Creator)
                .FirstOrDefaultAsync(lp => lp.LearningPathId == id && !lp.IsDeleted);

            if (learningPath == null)
                return false;

            // Validate status
            if (status.ToLower() != "active" && status.ToLower() != "inactive")
                throw new InvalidOperationException("Status must be 'Active' or 'Inactive'");

            learningPath.Status = status.ToLower() == "active" 
                ? Domain.Enums.LearningPathStatus.Active 
                : Domain.Enums.LearningPathStatus.Inactive;
            learningPath.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RestoreLearningPathAsync(int id)
        {
            // Use IgnoreQueryFilters() to bypass the automatic !IsDeleted filter
            // so we can find deleted learning paths for restoration
            var learningPath = await _unitOfWork.LearningPaths
                .GetQueryable()
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(lp => lp.LearningPathId == id && lp.IsDeleted);

            if (learningPath == null)
                return false;

            learningPath.IsDeleted = false;
            learningPath.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.LearningPaths.UpdateAsync(learningPath);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        private async Task<(int? levelId, string? levelName)> ResolveUserLevelAsync(int? levelId)
        {
            if (!levelId.HasValue || levelId.Value <= 0)
            {
                return (null, null);
            }

            var level = await _unitOfWork.UserLevelLookups.GetByIdAsync(levelId.Value);
            if (level == null || level.IsDeleted)
            {
                throw new InvalidOperationException("LevelId không hợp lệ");
            }
            if (!level.IsActive)
            {
                throw new InvalidOperationException("Level đã bị vô hiệu hóa");
            }

            return (level.LevelId, level.Name);
        }

        /// <summary>
        /// Calculate Duration của learning path từ tổng Duration của tất cả courses trong path (chỉ tính toán, không lưu DB)
        /// Duration của Course là số ngày để hoàn thành khóa học (đã là days), LearningPath = tổng Duration của tất cả courses
        /// </summary>
        private async Task<int> CalculateDurationFromCoursesAsync(int learningPathId)
        {
            var learningPath = await _unitOfWork.LearningPaths
                .GetQueryable()
                .Include(lp => lp.LearningPathItems)
                    .ThenInclude(lpi => lpi.Course)
                .FirstOrDefaultAsync(lp => lp.LearningPathId == learningPathId);

            if (learningPath == null) return 0;

            var courseIds = learningPath.LearningPathItems
                .Select(lpi => lpi.CourseId)
                .ToList();

            if (!courseIds.Any())
            {
                return 0;
            }

            return await CalculateDurationFromCourseIdsAsync(courseIds);
        }

        /// <summary>
        /// Calculate Duration từ danh sách course IDs (shared logic)
        /// Duration trả về là in days - tổng Duration của tất cả courses trong learning path
        /// </summary>
        private async Task<int> CalculateDurationFromCourseIdsAsync(List<int> courseIds)
        {
            // Lấy tất cả courses trong learning path
            var courses = await _unitOfWork.Courses
                .GetQueryable()
                .Where(c => courseIds.Contains(c.CourseId) && !c.IsDeleted)
                .ToListAsync();

            // Tính tổng Duration của tất cả courses
            // Course.Duration là số ngày để hoàn thành khóa học (đã là days)
            int totalDurationDays = courses
                .Where(c => c.Duration.HasValue && c.Duration.Value > 0)
                .Sum(c => c.Duration.Value);

            return totalDurationDays;
        }

        /// <summary>
        /// Recalculate và lưu Duration vào DB (dùng khi thêm/xóa courses)
        /// </summary>
        private async Task RecalculateLearningPathDurationAsync(int learningPathId)
        {
            var learningPath = await _unitOfWork.LearningPaths
                .GetQueryable()
                .Include(lp => lp.LearningPathItems)
                .FirstOrDefaultAsync(lp => lp.LearningPathId == learningPathId);

            if (learningPath == null) return;

            var courseIds = learningPath.LearningPathItems
                .Select(lpi => lpi.CourseId)
                .ToList();

            var totalDurationDays = courseIds.Any() 
                ? await CalculateDurationFromCourseIdsAsync(courseIds)
                : 0;

            // Note: Không lưu Duration vào DB nữa vì tính động
            // learningPath.Duration = totalDurationDays;
            // learningPath.UpdatedAt = DateTime.UtcNow;
            // await _unitOfWork.SaveChangesAsync();
        }
    }
}
