using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SkillUp.Application.DTOs;
using SkillUp.Application.Interfaces;
using SkillUp.Application.Exceptions;
using SkillUp.Domain.Entities;
using MiniExcelLibs;

namespace SkillUp.Application.Services
{
    public class LearningPathEnrollmentService : ILearningPathEnrollmentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public LearningPathEnrollmentService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<LearningPathEnrollmentDto> EnrollAsync(CreateLearningPathEnrollmentDto dto)
        {
            // Validate DTO
            if (dto == null)
                throw new ArgumentNullException(nameof(dto), "CreateLearningPathEnrollmentDto cannot be null");

            if (dto.UserId <= 0)
                throw new ArgumentException("UserId must be greater than 0", nameof(dto));

            if (dto.LearningPathId <= 0)
                throw new ArgumentException("LearningPathId must be greater than 0", nameof(dto));

            // Check user exists
            var user = await _unitOfWork.Users
                .Include(u => u.LevelLookup)
                .FirstOrDefaultAsync(u => u.UserId == dto.UserId && !u.IsDeleted);
            if (user == null) 
                throw new NotFoundException("User not found or has been deleted", "User", dto.UserId);

            // Check learning path exists
            var lp = await _unitOfWork.LearningPaths
                .Include(lp => lp.TargetLevelLookup)
                .FirstOrDefaultAsync(lp => lp.LearningPathId == dto.LearningPathId && !lp.IsDeleted);
            if (lp == null) 
                throw new NotFoundException("Learning path not found or has been deleted", "LearningPath", dto.LearningPathId);

            // Check level requirement: user.LevelId must be >= learningPath.LevelId (giống Course)
            if (lp.LevelId.HasValue)
            {
                var learningPathLevel = lp.LevelId.Value;
                if (!user.LevelId.HasValue)
                {
                    throw new InvalidOperationException("Bạn cần cập nhật Level trước khi enroll vào lộ trình học tập này.");
                }

                if (user.LevelId.Value < learningPathLevel)
                {
                    var userLevelName = user.LevelLookup?.Name ?? "Unknown";
                    var pathLevelName = lp.TargetLevelLookup?.Name ?? lp.Level ?? "Unknown";
                    
                    // Throw custom exception với structured error info
                    throw new InsufficientLevelException(
                        $"Your current level ({userLevelName}) is lower than the required level ({pathLevelName})",
                        userLevelName,
                        pathLevelName
                    );
                }
            }

            // Check for duplicate enrollment (chỉ check active enrollments)
            var exists = await _unitOfWork.LearningPathEnrollments
                .FirstOrDefaultAsync(e => e.UserId == dto.UserId && e.LearningPathId == dto.LearningPathId && !e.IsDeleted && e.IsActive);
            if (exists != null) 
                throw new DuplicateException("User already enrolled in this learning path", "LearningPathEnrollment", "UserId, LearningPathId", new { dto.UserId, dto.LearningPathId });
            
            // Nếu có enrollment cũ nhưng IsActive = false → restore (bật lại)
            var inactiveEnrollment = await _unitOfWork.LearningPathEnrollments
                .FirstOrDefaultAsync(e => e.UserId == dto.UserId && e.LearningPathId == dto.LearningPathId && !e.IsDeleted && !e.IsActive);
            if (inactiveEnrollment != null)
            {
                inactiveEnrollment.IsActive = true;
                inactiveEnrollment.UpdatedAt = DateTime.UtcNow;
                await _unitOfWork.LearningPathEnrollments.UpdateAsync(inactiveEnrollment);
                await _unitOfWork.SaveChangesAsync();
                
                // Reload với includes
                var restored = await _unitOfWork.LearningPathEnrollments
                    .Include(e => e.User)
                    .Include(e => e.LearningPath)
                        .ThenInclude(lp => lp.LearningPathItems)
                            .ThenInclude(lpi => lpi.Course)
                    .FirstAsync(e => e.LearningPathEnrollmentId == inactiveEnrollment.LearningPathEnrollmentId);
                
                var restoredDto = _mapper.Map<LearningPathEnrollmentDto>(restored);
                await PopulateCourseProgressAsync(restoredDto, dto.UserId);
                
                // Tính lại progressPct và status
                if (restoredDto.Items != null && restoredDto.Items.Any())
                {
                    var mandatoryItems = restoredDto.Items.Where(i => i.IsMandatory).ToList();
                    if (mandatoryItems.Any())
                    {
                        restoredDto.ProgressPct = Math.Round(mandatoryItems.Average(i => i.ProgressPct), 2);
                    }
                    
                    // Check mandatory courses Failed → LP Failed
                    var hasFailedMandatory = restoredDto.Items.Any(i => i.IsMandatory && i.EnrollmentStatus == "Failed");
                    if (hasFailedMandatory)
                    {
                        restoredDto.Status = "Failed";
                    }
                    else if (mandatoryItems.All(i => i.EnrollmentStatus == "Completed"))
                    {
                        restoredDto.Status = "Completed";
                    }
                    else
                    {
                        restoredDto.Status = "InProgress";
                    }
                }
                
                return restoredDto;
            }

            // Create enrollment entity
            var entity = new LearningPathEnrollment
            {
                UserId = dto.UserId,
                LearningPathId = dto.LearningPathId,
                Status = "InProgress",
                EnrollmentType = dto.EnrollmentType ?? "self-enrolled", // Default là self-enrolled
                StartedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };
            
            // Nếu là assigned enrollment, set HasActiveAssignment = true
            if (entity.EnrollmentType == "assigned")
            {
                user.HasActiveAssignment = true;
                await _unitOfWork.Users.UpdateAsync(user);
            }

            try
            {
                await _unitOfWork.LearningPathEnrollments.AddAsync(entity);
                await _unitOfWork.SaveChangesAsync();
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException dbEx)
            {
                // Re-throw với thông tin chi tiết hơn
                throw new InvalidOperationException(
                    $"Failed to save enrollment to database. UserId: {dto.UserId}, LearningPathId: {dto.LearningPathId}. " +
                    $"Error: {dbEx.InnerException?.Message ?? dbEx.Message}", 
                    dbEx);
            }

            // reload with includes
            var created = await _unitOfWork.LearningPathEnrollments
                .Include(e => e.User)
                .Include(e => e.LearningPath)
                    .ThenInclude(lp => lp.LearningPathItems)
                        .ThenInclude(lpi => lpi.Course)
                .FirstAsync(e => e.LearningPathEnrollmentId == entity.LearningPathEnrollmentId);

            var result = _mapper.Map<LearningPathEnrollmentDto>(created);
            await PopulateCourseProgressAsync(result, dto.UserId);
            
            // Tính lại progressPct và status cho enrollment mới
            if (result.Items != null && result.Items.Any())
            {
                // Chỉ tính % progress dựa trên MANDATORY courses
                var mandatoryItems = result.Items.Where(i => i.IsMandatory).ToList();
                if (mandatoryItems.Any())
                {
                    var totalProgress = mandatoryItems.Sum(i => i.ProgressPct);
                    result.ProgressPct = Math.Round(totalProgress / mandatoryItems.Count, 2);
                }
                else
                {
                    var totalProgress = result.Items.Sum(i => i.ProgressPct);
                    result.ProgressPct = Math.Round(totalProgress / result.Items.Count, 2);
                }
                
                // Chỉ check MANDATORY courses Failed → LP Failed
                var hasFailedMandatory = result.Items.Any(i => i.IsMandatory && i.EnrollmentStatus == "Failed");
                
                if (hasFailedMandatory)
                {
                    result.Status = "Failed";
                }
                else
                {
                    if (mandatoryItems.Any())
                    {
                        var allMandatoryCompleted = mandatoryItems.All(i => i.EnrollmentStatus == "Completed");
                        if (allMandatoryCompleted)
                        {
                            result.Status = "Completed";
                        }
                        else if (mandatoryItems.Any(i => i.ProgressPct > 0 || i.EnrollmentStatus == "InProgress"))
                        {
                            result.Status = "InProgress";
                        }
                        else
                        {
                            result.Status = "NotStarted";
                        }
                    }
                    else
                    {
                        // Không có mandatory courses
                        if (result.Items.All(i => i.EnrollmentStatus == "Completed"))
                        {
                            result.Status = "Completed";
                        }
                        else if (result.Items.Any(i => i.ProgressPct > 0 || i.EnrollmentStatus == "InProgress"))
                        {
                            result.Status = "InProgress";
                        }
                        else
                        {
                            result.Status = "NotStarted";
                        }
                    }
                }
            }
            
            return result;
        }

        public async Task<LearningPathEnrollmentDto?> GetAsync(int id)
        {
            var item = await _unitOfWork.LearningPathEnrollments
                .Include(e => e.User)
                .Include(e => e.LearningPath)
                    .ThenInclude(lp => lp.LearningPathItems)
                        .ThenInclude(lpi => lpi.Course)
                .FirstOrDefaultAsync(e => e.LearningPathEnrollmentId == id);

            if (item == null) return null;

            var result = _mapper.Map<LearningPathEnrollmentDto>(item);
            await PopulateCourseProgressAsync(result, item.UserId);
            
            // Tính lại progressPct và status dựa trên progress của courses
            if (result.Items != null && result.Items.Any())
            {
                // Chỉ tính % progress dựa trên MANDATORY courses
                var mandatoryItems = result.Items.Where(i => i.IsMandatory).ToList();
                if (mandatoryItems.Any())
                {
                    var totalProgress = mandatoryItems.Sum(i => i.ProgressPct);
                    result.ProgressPct = Math.Round(totalProgress / mandatoryItems.Count, 2);
                }
                else
                {
                    var totalProgress = result.Items.Sum(i => i.ProgressPct);
                    result.ProgressPct = Math.Round(totalProgress / result.Items.Count, 2);
                }
                
                // Chỉ check MANDATORY courses Failed → LP Failed
                var hasFailedMandatory = result.Items.Any(i => i.IsMandatory && i.EnrollmentStatus == "Failed");
                
                if (hasFailedMandatory)
                {
                    result.Status = "Failed";
                }
                else
                {
                    if (mandatoryItems.Any())
                    {
                        var allMandatoryCompleted = mandatoryItems.All(i => i.EnrollmentStatus == "Completed");
                        if (allMandatoryCompleted)
                        {
                            result.Status = "Completed";
                        }
                        else if (mandatoryItems.Any(i => i.ProgressPct > 0 || i.EnrollmentStatus == "InProgress"))
                        {
                            result.Status = "InProgress";
                        }
                        else
                        {
                            result.Status = "NotStarted";
                        }
                    }
                    else
                    {
                        if (result.Items.All(i => i.EnrollmentStatus == "Completed"))
                        {
                            result.Status = "Completed";
                        }
                        else if (result.Items.Any(i => i.ProgressPct > 0 || i.EnrollmentStatus == "InProgress"))
                        {
                            result.Status = "InProgress";
                        }
                        else
                        {
                            result.Status = "NotStarted";
                        }
                    }
                }
            }
            else
            {
                result.ProgressPct = 0;
                result.Status = "NotStarted";
            }
            
            return result;
        }

        public async Task<IEnumerable<LearningPathEnrollmentDto>> GetByUserAsync(int userId)
        {
            var items = await _unitOfWork.LearningPathEnrollments
                .Include(e => e.User)
                .Include(e => e.LearningPath)
                    .ThenInclude(lp => lp.LearningPathItems)
                        .ThenInclude(lpi => lpi.Course)
                .Where(e => e.UserId == userId && !e.IsDeleted && e.IsActive)
                .ToListAsync();

            var results = _mapper.Map<IEnumerable<LearningPathEnrollmentDto>>(items).ToList();

            // Populate course progress for each enrollment AND calculate overall progress
            foreach (var result in results)
            {
                await PopulateCourseProgressAsync(result, userId);
                
                // Tính lại progressPct và status dựa trên progress của courses
                if (result.Items != null && result.Items.Any())
                {
                    // Chỉ tính % progress dựa trên MANDATORY courses
                    var mandatoryItems = result.Items.Where(item => item.IsMandatory).ToList();
                    if (mandatoryItems.Any())
                    {
                        var totalProgress = mandatoryItems.Sum(item => item.ProgressPct);
                        result.ProgressPct = Math.Round(totalProgress / mandatoryItems.Count, 2);
                    }
                    else
                    {
                        // Nếu không có mandatory, tính tất cả courses
                        var totalProgress = result.Items.Sum(item => item.ProgressPct);
                        result.ProgressPct = Math.Round(totalProgress / result.Items.Count, 2);
                    }
                    
                    // Chỉ check MANDATORY courses Failed → LP Failed (Optional Failed không ảnh hưởng)
                    var hasFailedMandatory = result.Items.Any(item => item.IsMandatory && item.EnrollmentStatus == "Failed");
                    
                    if (hasFailedMandatory)
                    {
                        // Nếu có mandatory course nào Failed → Learning Path status = "Failed"
                        result.Status = "Failed";
                    }
                    else
                    {
                        // Xác định status dựa trên mandatory courses
                        if (mandatoryItems.Any())
                        {
                            // Check tất cả mandatory courses đã Completed
                            var allMandatoryCompleted = mandatoryItems.All(item => item.EnrollmentStatus == "Completed");
                            if (allMandatoryCompleted)
                            {
                                // Hoàn thành tất cả mandatory → LP Completed (không cần quan tâm optional)
                                result.Status = "Completed";
                            }
                            else if (mandatoryItems.Any(item => item.ProgressPct > 0 || item.EnrollmentStatus == "InProgress"))
                            {
                                result.Status = "InProgress";
                            }
                            else
                            {
                                result.Status = "NotStarted";
                            }
                        }
                        else
                        {
                            // Nếu không có mandatory courses, dựa vào tất cả courses
                            if (result.Items.All(item => item.EnrollmentStatus == "Completed"))
                            {
                                result.Status = "Completed";
                            }
                            else if (result.Items.Any(item => item.ProgressPct > 0 || item.EnrollmentStatus == "InProgress"))
                            {
                                result.Status = "InProgress";
                            }
                            else
                            {
                                result.Status = "NotStarted";
                            }
                        }
                    }
                }
                else
                {
                    result.ProgressPct = 0;
                    result.Status = "NotStarted";
                }
            }

            return results;
        }

        public async Task<IEnumerable<LearningPathEnrollmentDto>> GetByLearningPathAsync(int learningPathId)
        {
            var items = await _unitOfWork.LearningPathEnrollments
                .Include(e => e.User)
                .Include(e => e.LearningPath)
                    .ThenInclude(lp => lp.LearningPathItems)
                        .ThenInclude(lpi => lpi.Course)
                .Where(e => e.LearningPathId == learningPathId && !e.IsDeleted && e.IsActive)
                .ToListAsync();
            return _mapper.Map<IEnumerable<LearningPathEnrollmentDto>>(items);
        }

        public async Task<LearningPathEnrollmentDto?> UpdateAsync(int id, UpdateLearningPathEnrollmentDto dto)
        {
            var entity = await _unitOfWork.LearningPathEnrollments.GetByIdAsync(id);
            if (entity == null) return null;

            if (dto.ProgressPct.HasValue) entity.ProgressPct = dto.ProgressPct.Value;
            if (!string.IsNullOrEmpty(dto.Status)) entity.Status = dto.Status;
            if (dto.SoftDelete.HasValue && dto.SoftDelete.Value) entity.IsDeleted = true;
            if (dto.IsActive.HasValue) entity.IsActive = dto.IsActive.Value;

            entity.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync();

            var updated = await _unitOfWork.LearningPathEnrollments
                .Include(e => e.User)
                .Include(e => e.LearningPath)
                    .ThenInclude(lp => lp.LearningPathItems)
                        .ThenInclude(lpi => lpi.Course)
                .FirstAsync(e => e.LearningPathEnrollmentId == id);

            return _mapper.Map<LearningPathEnrollmentDto>(updated);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var entity = await _unitOfWork.LearningPathEnrollments.GetByIdAsync(id);
            if (entity == null) return false;
            // Xóa thật sự (IsDeleted = true) - dành cho admin
            entity.IsDeleted = true;
            entity.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ToggleActiveAsync(int id, bool isActive)
        {
            var entity = await _unitOfWork.LearningPathEnrollments.GetByIdAsync(id);
            if (entity == null) return false;
            // Tắt/bật enrollment (IsActive) - dành cho unenroll/re-enroll
            entity.IsActive = isActive;
            entity.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        // New methods for Manager Dashboard
        public async Task<LearningPathEnrollmentStatisticsDto> GetStatisticsAsync()
        {
            var allEnrollments = await _unitOfWork.LearningPathEnrollments
                .GetQueryable()
                .Where(e => !e.IsDeleted && e.IsActive)
                .ToListAsync();

            var statistics = new LearningPathEnrollmentStatisticsDto
            {
                TotalEnrollments = allEnrollments.Count,
                ActiveEnrollments = allEnrollments.Count(e => e.ProgressPct > 0 && e.ProgressPct < 100),
                CompletedEnrollments = allEnrollments.Count(e => e.ProgressPct == 100)
            };

            return statistics;
        }

        public async Task<PagedDetailedEnrollmentsDto> GetAllDetailedEnrollmentsAsync(int page, int pageSize, string? search, string? dateFrom = null, string? dateTo = null)
        {
            // Base query with includes (trả về cả active và inactive - FE sẽ tự filter và đổi icon)
            // IsActive = true → Enrolled
            // IsActive = false → Unenrolled
            var query = _unitOfWork.LearningPathEnrollments
                .Include(e => e.User)
                .Include(e => e.LearningPath)
                    .ThenInclude(lp => lp.LearningPathItems)
                .Where(e => !e.IsDeleted);

            // Apply search filter
            if (!string.IsNullOrWhiteSpace(search))
            {
                var searchLower = search.ToLower();
                query = query.Where(e =>
                    e.User.FullName.ToLower().Contains(searchLower) ||
                    e.User.Email.ToLower().Contains(searchLower) ||
                    e.LearningPath.Name.ToLower().Contains(searchLower)
                );
            }

            // Apply date filter (filter theo StartedAt)
            // Parse date với format yyyy-MM-dd và coi như GMT+7 (giờ Việt Nam), sau đó convert sang UTC
            // FE gửi date theo giờ Việt Nam (GMT+7), cần convert sang UTC để so sánh với DB
            if (!string.IsNullOrWhiteSpace(dateFrom) && DateTime.TryParseExact(dateFrom, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var fromDate))
            {
                // Coi dateFrom là 00:00:00 GMT+7, convert sang UTC (trừ 7 giờ)
                var fromDateVietnam = fromDate.Date; // 2025-12-22 00:00:00 (GMT+7)
                var fromDateUtc = fromDateVietnam.AddHours(-7); // 2025-12-21 17:00:00 UTC
                query = query.Where(e => (e.StartedAt ?? e.CreatedAt) >= fromDateUtc);
            }

            if (!string.IsNullOrWhiteSpace(dateTo) && DateTime.TryParseExact(dateTo, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var toDate))
            {
                // Coi dateTo là 23:59:59.999 GMT+7, convert sang UTC (trừ 7 giờ)
                var toDateVietnam = toDate.Date.AddDays(1).AddTicks(-1); // 2025-12-22 23:59:59.999 (GMT+7)
                var toDateUtc = toDateVietnam.AddHours(-7); // 2025-12-22 16:59:59.999 UTC
                query = query.Where(e => (e.StartedAt ?? e.CreatedAt) <= toDateUtc);
            }

            // Get total count
            var total = await query.CountAsync();

            // Apply pagination
            var enrollments = await query
                .OrderByDescending(e => e.StartedAt ?? e.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // Map to DetailedEnrollmentDto with calculated fields
            var items = new List<DetailedEnrollmentDto>();

            foreach (var enrollment in enrollments)
            {
                var totalCourses = enrollment.LearningPath.LearningPathItems.Count;

                // Get course IDs in this learning path
                var courseIds = enrollment.LearningPath.LearningPathItems.Select(lpi => lpi.CourseId).ToList();

                // Dùng LearningProgress thay vì Enrollment để đảm bảo consistency
                var progressList = await _unitOfWork.LearningProgresses
                    .GetQueryable()
                    .Where(lp =>
                        courseIds.Contains(lp.CourseId) &&
                        lp.UserId == enrollment.UserId &&
                        !lp.IsDeleted
                    )
                    .ToListAsync();

                // Tính completed courses từ LearningProgress
                var completedCourses = progressList.Count(lp => lp.ProgressPct >= 100);

                // Xác định mandatory items và tính progressPct chỉ từ MANDATORY courses
                var mandatoryItems = enrollment.LearningPath.LearningPathItems.Where(lpi => lpi.IsMandatory).ToList();
                var mandatoryCourseIds = mandatoryItems.Select(lpi => lpi.CourseId).ToList();
                
                decimal progressPct = 0;
                if (mandatoryItems.Any())
                {
                    var mandatoryProgress = progressList.Where(lp => mandatoryCourseIds.Contains(lp.CourseId)).Sum(lp => lp.ProgressPct);
                    progressPct = Math.Round(mandatoryProgress / mandatoryItems.Count, 2);
                }
                else if (totalCourses > 0)
                {
                    var totalProgress = progressList.Sum(lp => lp.ProgressPct);
                    progressPct = Math.Round(totalProgress / totalCourses, 2);
                }

                // Xác định status dựa trên mandatory courses
                string status;
                
                if (mandatoryItems.Any())
                {
                    var completedMandatory = progressList.Count(lp => 
                        mandatoryCourseIds.Contains(lp.CourseId) && lp.ProgressPct >= 100);
                    
                    // Check mandatory failed
                    var failedMandatory = progressList.Any(lp => 
                        mandatoryCourseIds.Contains(lp.CourseId) && lp.Status == "Failed");
                    
                    if (failedMandatory)
                        status = "Failed";
                    else if (completedMandatory >= mandatoryItems.Count)
                        status = "Completed";
                    else if (progressList.Any(lp => mandatoryCourseIds.Contains(lp.CourseId) && lp.ProgressPct > 0))
                        status = "InProgress";
                    else
                        status = "NotStarted";
                }
                else
                {
                    // Nếu không có mandatory courses
                    if (progressPct >= 100)
                        status = "Completed";
                    else if (progressPct > 0)
                        status = "InProgress";
                    else
                        status = "NotStarted";
                }

                items.Add(new DetailedEnrollmentDto
                {
                    LearningPathEnrollmentId = enrollment.LearningPathEnrollmentId,
                    UserId = enrollment.UserId,
                    UserName = enrollment.User.FullName,
                    UserEmail = enrollment.User.Email,
                    UserAvatar = enrollment.User.AvatarUrl,
                    LearningPathId = enrollment.LearningPathId,
                    LearningPathName = enrollment.LearningPath.Name,
                    ProgressPct = progressPct,
                    EnrollmentType = enrollment.EnrollmentType ?? "self-enrolled", // Default nếu null
                    Status = status,
                    StartedAt = enrollment.StartedAt,
                    CompletedAt = enrollment.CompletedAt,
                    TotalCourses = totalCourses,
                    CompletedCourses = completedCourses,
                    IsActive = enrollment.IsActive
                });
            }

            return new PagedDetailedEnrollmentsDto
            {
                Items = items,
                Total = total,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling((double)total / pageSize)
            };
        }

        // Helper method to populate course progress for each item in a learning path enrollment
        private async Task PopulateCourseProgressAsync(LearningPathEnrollmentDto enrollment, int userId)
        {
            if (enrollment.Items == null || !enrollment.Items.Any())
                return;

            // Get all course IDs in this learning path
            var courseIds = enrollment.Items.Select(item => item.CourseId).ToList();

            // Lấy cả LearningProgress và Enrollment để check status đầy đủ
            var progressList = await _unitOfWork.LearningProgresses
                .GetQueryable()
                .Where(lp => courseIds.Contains(lp.CourseId) && lp.UserId == userId && !lp.IsDeleted)
                .ToDictionaryAsync(lp => lp.CourseId, lp => lp);

            var enrollmentList = await _unitOfWork.Enrollments
                .GetQueryable()
                .Where(e => courseIds.Contains(e.CourseId) && e.UserId == userId && !e.IsDeleted)
                .ToDictionaryAsync(e => e.CourseId, e => e);

            // Populate progress fields for each item
            foreach (var item in enrollment.Items)
            {
                // Check Enrollment.Status trước (có thể có "Failed" từ deadline)
                if (enrollmentList.TryGetValue(item.CourseId, out var enrollmentEntity))
                {
                    // Check deadline trước: Nếu quá deadline → "Failed"
                    var now = DateTime.UtcNow.AddHours(7);
                    if (enrollmentEntity.Deadline.HasValue && now > enrollmentEntity.Deadline.Value && 
                        enrollmentEntity.Status != "Completed")
                    {
                        item.ProgressPct = enrollmentEntity.ProgressPct;
                        item.EnrollmentStatus = "Failed";
                        continue;
                    }

                    // Nếu Enrollment.Status = "Failed" → giữ nguyên "Failed"
                    if (enrollmentEntity.Status == "Failed")
                    {
                        item.ProgressPct = enrollmentEntity.ProgressPct;
                        item.EnrollmentStatus = "Failed";
                        continue;
                    }
                }

                // Sau đó check LearningProgress.Status (có thể có "Failed" từ quiz)
                if (progressList.TryGetValue(item.CourseId, out var progress))
                {
                    item.ProgressPct = progress.ProgressPct;
                    // LearningProgress.Status có thể là: NotStarted, InProgress, Completed, Failed
                    item.EnrollmentStatus = progress.Status;
                }
                else
                {
                    // User not enrolled/started in this course yet
                    item.ProgressPct = 0;
                    item.EnrollmentStatus = "NotStarted";
                }
            }
        }

        /// <summary>
        /// Check xem Learning Path đã hoàn thành chưa
        /// Learning Path completed = tất cả mandatory courses đã completed và overall progress >= 100%
        /// </summary>
        public async Task<bool> IsLearningPathCompletedAsync(int userId, int learningPathId)
        {
            var enrollment = await _unitOfWork.LearningPathEnrollments
                .GetQueryable()
                .Include(e => e.LearningPath)
                    .ThenInclude(lp => lp.LearningPathItems)
                        .ThenInclude(lpi => lpi.Course)
                .FirstOrDefaultAsync(e => e.UserId == userId && e.LearningPathId == learningPathId && !e.IsDeleted);

            if (enrollment == null || enrollment.Status == "Completed")
                return false;

            // Lấy tất cả courses trong learning path
            var courseIds = enrollment.LearningPath.LearningPathItems
                .Where(lpi => !lpi.Course.IsDeleted)
                .Select(lpi => lpi.CourseId)
                .ToList();

            if (!courseIds.Any())
                return false;

            // Lấy progress của tất cả courses
            var progressList = await _unitOfWork.LearningProgresses
                .GetQueryable()
                .Where(lp => courseIds.Contains(lp.CourseId) && lp.UserId == userId && !lp.IsDeleted)
                .ToListAsync();

            var progressDict = progressList.ToDictionary(lp => lp.CourseId, lp => lp);

            // Check mandatory courses
            var mandatoryItems = enrollment.LearningPath.LearningPathItems
                .Where(lpi => lpi.IsMandatory && !lpi.Course.IsDeleted)
                .ToList();

            if (mandatoryItems.Any())
            {
                // Tất cả mandatory courses phải completed
                var allMandatoryCompleted = mandatoryItems.All(item =>
                {
                    if (progressDict.TryGetValue(item.CourseId, out var progress))
                    {
                        return progress.Status == "Completed" && progress.ProgressPct >= 100;
                    }
                    return false;
                });

                if (!allMandatoryCompleted)
                    return false;
            }

            // Check overall progress >= 100%
            decimal totalProgress = 0;
            foreach (var courseId in courseIds)
            {
                if (progressDict.TryGetValue(courseId, out var progress))
                    totalProgress += progress.ProgressPct;
            }

            var averageProgress = courseIds.Any() ? totalProgress / courseIds.Count : 0;
            
            return averageProgress >= 100;
        }

        /// <summary>
        /// Check và update Learning Path enrollment status khi course completed
        /// </summary>
        public async Task CheckAndUpdateLearningPathStatusAsync(int userId, int learningPathId)
        {
            var enrollment = await _unitOfWork.LearningPathEnrollments
                .FirstOrDefaultAsync(e => e.UserId == userId && e.LearningPathId == learningPathId && !e.IsDeleted && e.IsActive);

            if (enrollment == null || enrollment.Status == "Completed")
                return;

            // Check xem Learning Path đã hoàn thành chưa
            if (await IsLearningPathCompletedAsync(userId, learningPathId))
            {
                enrollment.Status = "Completed";
                enrollment.CompletedAt = DateTime.UtcNow;
                enrollment.UpdatedAt = DateTime.UtcNow;
                await _unitOfWork.LearningPathEnrollments.UpdateAsync(enrollment);

                // Nếu là assigned enrollment → check assignment status
                if (enrollment.EnrollmentType == "assigned")
                {
                    await CheckAndUpdateAssignmentStatusAsync(userId);
                }

                await _unitOfWork.SaveChangesAsync();
            }
        }

        /// <summary>
        /// Check và update assignment status khi tất cả assigned Learning Paths completed
        /// </summary>
        public async Task CheckAndUpdateAssignmentStatusAsync(int userId)
        {
            // Lấy tất cả assigned enrollments chưa completed (chỉ active)
            var assignedEnrollments = await _unitOfWork.LearningPathEnrollments
                .GetQueryable()
                .Where(e => e.UserId == userId 
                         && e.EnrollmentType == "assigned"
                         && !e.IsDeleted
                         && e.IsActive)
                .ToListAsync();

            if (!assignedEnrollments.Any())
            {
                // Không có assigned enrollment → set hasActiveAssignment = false
                var user = await _unitOfWork.Users.FindAsync(u => u.UserId == userId);
                if (user.Any())
                {
                    var userEntity = user.First();
                    userEntity.HasActiveAssignment = false;
                    await _unitOfWork.Users.UpdateAsync(userEntity);
                    await _unitOfWork.SaveChangesAsync();
                }
                return;
            }

            // Check từng enrollment xem đã completed chưa
            bool allCompleted = true;
            foreach (var enrollment in assignedEnrollments)
            {
                // Nếu status chưa là Completed, check lại
                if (enrollment.Status != "Completed")
                {
                    if (await IsLearningPathCompletedAsync(userId, enrollment.LearningPathId))
                    {
                        // Update status nếu chưa update
                        enrollment.Status = "Completed";
                        enrollment.CompletedAt = DateTime.UtcNow;
                        enrollment.UpdatedAt = DateTime.UtcNow;
                        await _unitOfWork.LearningPathEnrollments.UpdateAsync(enrollment);
                    }
                    else
                    {
                        allCompleted = false;
                    }
                }
            }

            // Nếu tất cả đã completed → set hasActiveAssignment = false
            if (allCompleted)
            {
                var user = await _unitOfWork.Users.FindAsync(u => u.UserId == userId);
                if (user.Any())
                {
                    var userEntity = user.First();
                    userEntity.HasActiveAssignment = false;
                    await _unitOfWork.Users.UpdateAsync(userEntity);
                }
            }

            await _unitOfWork.SaveChangesAsync();
        }

        /// <summary>
        /// Trigger khi Course completed - check và update tất cả Learning Paths chứa course này
        /// </summary>
        public async Task OnCourseCompletedAsync(int userId, int courseId)
        {
            // Tìm tất cả Learning Paths chứa course này
            var learningPathIds = await _unitOfWork.LearningPathItems
                .GetQueryable()
                .Where(item => item.CourseId == courseId && !item.Course.IsDeleted)
                .Select(item => item.LearningPathId)
                .Distinct()
                .ToListAsync();

            // Check và update status cho từng Learning Path
            foreach (var pathId in learningPathIds)
            {
                await CheckAndUpdateLearningPathStatusAsync(userId, pathId);
            }
        }

        /// <summary>
        /// Get user by ID (helper method)
        /// </summary>
        public async Task<Domain.Entities.User?> GetUserAsync(int userId)
        {
            return await _unitOfWork.Users
                .FirstOrDefaultAsync(u => u.UserId == userId && !u.IsDeleted);
        }

        /// <summary>
        /// Check xem user có active assignments không
        /// </summary>
        public async Task<bool> HasActiveAssignmentsAsync(int userId)
        {
            var assignedEnrollments = await _unitOfWork.LearningPathEnrollments
                .GetQueryable()
                .Where(e => e.UserId == userId 
                         && e.EnrollmentType == "assigned"
                         && e.Status != "Completed"
                         && !e.IsDeleted
                         && e.IsActive)
                .ToListAsync();

            if (!assignedEnrollments.Any())
                return false;

            // Check từng enrollment xem đã completed chưa
            foreach (var enrollment in assignedEnrollments)
            {
                if (!await IsLearningPathCompletedAsync(userId, enrollment.LearningPathId))
                {
                    return true; // Có ít nhất 1 assignment chưa completed
                }
            }

            return false; // Tất cả đã completed
        }

        /// <summary>
        /// Đồng bộ lại field HasActiveAssignment dựa trên enrollment status
        /// </summary>
        public async Task SyncHasActiveAssignmentAsync(int userId)
        {
            var hasActive = await HasActiveAssignmentsAsync(userId);
            
            var user = await _unitOfWork.Users
                .FirstOrDefaultAsync(u => u.UserId == userId && !u.IsDeleted);
            
            if (user != null)
            {
                user.HasActiveAssignment = hasActive;
                await _unitOfWork.Users.UpdateAsync(user);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        public async Task<byte[]> ExportToExcelAsync(string? search, string? enrollmentType, string? dateFrom = null, string? dateTo = null)
        {
            // Base query with includes (export cả active và inactive)
            var query = _unitOfWork.LearningPathEnrollments
                .Include(e => e.User)
                .Include(e => e.LearningPath)
                    .ThenInclude(lp => lp.LearningPathItems)
                .Where(e => !e.IsDeleted);

            // Apply search filter
            if (!string.IsNullOrWhiteSpace(search))
            {
                var searchLower = search.ToLower();
                query = query.Where(e =>
                    e.User.FullName.ToLower().Contains(searchLower) ||
                    e.User.Email.ToLower().Contains(searchLower) ||
                    e.LearningPath.Name.ToLower().Contains(searchLower)
                );
            }

            // Apply enrollmentType filter
            if (!string.IsNullOrWhiteSpace(enrollmentType))
            {
                var enrollmentTypeLower = enrollmentType.ToLower();
                query = query.Where(e => 
                    (e.EnrollmentType ?? "self-enrolled").ToLower() == enrollmentTypeLower
                );
            }

            // Apply date filter (filter theo StartedAt)
            // Parse date với format yyyy-MM-dd và coi như GMT+7 (giờ Việt Nam), sau đó convert sang UTC
            // FE gửi date theo giờ Việt Nam (GMT+7), cần convert sang UTC để so sánh với DB
            if (!string.IsNullOrWhiteSpace(dateFrom) && DateTime.TryParseExact(dateFrom, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var fromDate))
            {
                // Coi dateFrom là 00:00:00 GMT+7, convert sang UTC (trừ 7 giờ)
                var fromDateVietnam = fromDate.Date; // 2025-12-22 00:00:00 (GMT+7)
                var fromDateUtc = fromDateVietnam.AddHours(-7); // 2025-12-21 17:00:00 UTC
                query = query.Where(e => (e.StartedAt ?? e.CreatedAt) >= fromDateUtc);
            }

            if (!string.IsNullOrWhiteSpace(dateTo) && DateTime.TryParseExact(dateTo, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var toDate))
            {
                // Coi dateTo là 23:59:59.999 GMT+7, convert sang UTC (trừ 7 giờ)
                var toDateVietnam = toDate.Date.AddDays(1).AddTicks(-1); // 2025-12-22 23:59:59.999 (GMT+7)
                var toDateUtc = toDateVietnam.AddHours(-7); // 2025-12-22 16:59:59.999 UTC
                query = query.Where(e => (e.StartedAt ?? e.CreatedAt) <= toDateUtc);
            }

            // Get all enrollments (không phân trang)
            var enrollments = await query
                .OrderByDescending(e => e.StartedAt ?? e.CreatedAt)
                .ToListAsync();

            // Map to DetailedEnrollmentDto with calculated fields
            var items = new List<DetailedEnrollmentDto>();

            foreach (var enrollment in enrollments)
            {
                var totalCourses = enrollment.LearningPath.LearningPathItems.Count;

                // Get course IDs in this learning path
                var courseIds = enrollment.LearningPath.LearningPathItems.Select(lpi => lpi.CourseId).ToList();

                // Dùng LearningProgress thay vì Enrollment để đảm bảo consistency
                var progressList = await _unitOfWork.LearningProgresses
                    .GetQueryable()
                    .Where(lp =>
                        courseIds.Contains(lp.CourseId) &&
                        lp.UserId == enrollment.UserId &&
                        !lp.IsDeleted
                    )
                    .ToListAsync();

                // Tính completed courses từ LearningProgress
                var completedCourses = progressList.Count(lp => lp.ProgressPct >= 100);

                // Xác định mandatory items và tính progressPct chỉ từ MANDATORY courses
                var mandatoryItems = enrollment.LearningPath.LearningPathItems.Where(lpi => lpi.IsMandatory).ToList();
                var mandatoryCourseIds = mandatoryItems.Select(lpi => lpi.CourseId).ToList();
                
                decimal progressPct = 0;
                if (mandatoryItems.Any())
                {
                    var mandatoryProgress = progressList.Where(lp => mandatoryCourseIds.Contains(lp.CourseId)).Sum(lp => lp.ProgressPct);
                    progressPct = Math.Round(mandatoryProgress / mandatoryItems.Count, 2);
                }
                else if (totalCourses > 0)
                {
                    var totalProgress = progressList.Sum(lp => lp.ProgressPct);
                    progressPct = Math.Round(totalProgress / totalCourses, 2);
                }

                // Xác định status dựa trên mandatory courses
                string status;
                
                if (mandatoryItems.Any())
                {
                    var completedMandatory = progressList.Count(lp => 
                        mandatoryCourseIds.Contains(lp.CourseId) && lp.ProgressPct >= 100);
                    
                    // Check mandatory failed
                    var failedMandatory = progressList.Any(lp => 
                        mandatoryCourseIds.Contains(lp.CourseId) && lp.Status == "Failed");
                    
                    if (failedMandatory)
                        status = "Failed";
                    else if (completedMandatory >= mandatoryItems.Count)
                        status = "Completed";
                    else if (progressList.Any(lp => mandatoryCourseIds.Contains(lp.CourseId) && lp.ProgressPct > 0))
                        status = "InProgress";
                    else
                        status = "NotStarted";
                }
                else
                {
                    // Nếu không có mandatory courses
                    if (progressPct >= 100)
                        status = "Completed";
                    else if (progressPct > 0)
                        status = "InProgress";
                    else
                        status = "NotStarted";
                }

                items.Add(new DetailedEnrollmentDto
                {
                    LearningPathEnrollmentId = enrollment.LearningPathEnrollmentId,
                    UserId = enrollment.UserId,
                    UserName = enrollment.User.FullName,
                    UserEmail = enrollment.User.Email,
                    UserAvatar = enrollment.User.AvatarUrl,
                    LearningPathId = enrollment.LearningPathId,
                    LearningPathName = enrollment.LearningPath.Name,
                    ProgressPct = progressPct,
                    EnrollmentType = enrollment.EnrollmentType ?? "self-enrolled",
                    Status = status,
                    StartedAt = enrollment.StartedAt,
                    CompletedAt = enrollment.CompletedAt,
                    TotalCourses = totalCourses,
                    CompletedCourses = completedCourses,
                    IsActive = enrollment.IsActive
                });
            }

            // Tạo danh sách objects để export (dùng Dictionary để có tên cột với space)
            var exportData = items.Select((e, index) => new Dictionary<string, object>
            {
                ["User Name"] = e.UserName,
                ["User Email"] = e.UserEmail,
                ["Learning Path"] = e.LearningPathName,
                ["Enrollment Type"] = e.EnrollmentType == "assigned" ? "Assigned" : "Self-Enrolled",
                ["Progress (%)"] = $"{e.ProgressPct:F2}",
                ["Status"] = e.Status,
                ["Start Date"] = e.StartedAt.HasValue ? e.StartedAt.Value.ToString("MM/dd/yyyy") : "",
                ["Completed Date"] = e.CompletedAt.HasValue ? e.CompletedAt.Value.ToString("MM/dd/yyyy") : "",
                ["Total Courses"] = e.TotalCourses,
                ["Completed Courses"] = e.CompletedCourses
            }).ToList();

            // Tạo Excel file
            using var stream = new MemoryStream();
            MiniExcel.SaveAs(stream, exportData);
            return stream.ToArray();
        }
    }
}


