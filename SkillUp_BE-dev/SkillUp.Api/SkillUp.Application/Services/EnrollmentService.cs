using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SkillUp.Application.DTOs;
using SkillUp.Application.Interfaces;
using SkillUp.Application.Exceptions;
using SkillUp.Domain.Entities;

namespace SkillUp.Application.Services
{
    public class EnrollmentService : IEnrollmentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IConfiguration _configuration;
        private readonly IMapper _mapper;

        public EnrollmentService(IUnitOfWork unitOfWork, IConfiguration configuration, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _configuration = configuration;
            _mapper = mapper;
        }

        public async Task<IEnumerable<EnrollmentDto>> GetAllEnrollmentAsync()
        {
            var enrollments = await _unitOfWork.Enrollments
                .Include(e => e.User)
                .Include(e => e.Course)
                .ThenInclude(e => e.Lessons)
                .ToListAsync();
            return _mapper.Map<IEnumerable<EnrollmentDto>>(enrollments);
        }

        public async Task<EnrollmentDto?> GetEnrollmentByIdAsync(int id)
        {
            var enrollment = await _unitOfWork.Enrollments
                .Include(e => e.User)
                .Include(e => e.Course)
                .ThenInclude(e => e.Lessons)
                .FirstOrDefaultAsync(e => e.EnrollmentId == id);
            if (enrollment == null) return null;
            
            // Kiểm tra deadline và tự động chuyển sang "Failed" nếu quá deadline
            await CheckAndUpdateDeadlineStatusAsync(enrollment.UserId, enrollment.CourseId);
            
            // Reload enrollment sau khi có thể đã được update
            enrollment = await _unitOfWork.Enrollments
                .Include(e => e.User)
                .Include(e => e.Course)
                .ThenInclude(e => e.Lessons)
                .FirstOrDefaultAsync(e => e.EnrollmentId == id);
            if (enrollment == null) return null;
            
            return _mapper.Map<EnrollmentDto>(enrollment);
        }


        // service tạo enrollment với các validation
        public async Task<EnrollmentDto> CreateEnrollmentAsync(CreateEnrollmentDto dto)
        // cái CreateEnrollmentDto chỉ có 2 trường là UserId và CourseId
        {
            // kiểm tra user có tồn tại hay không bằng cách truyền UserId vào
            // đồng thời load luôn LevelLookup của user để kiểm tra level requirement của course
            var user = await _unitOfWork.Users
                .Include(u => u.LevelLookup)
                .FirstOrDefaultAsync(u => u.UserId == dto.UserId);
            if (user == null)
                throw new Exceptions.NotFoundException("User not found", "User", dto.UserId);

            // kiểm tra xem course có tồn tại hay không bằng cách truyền CourseId vào
            // load luôn cả level requirement của course
            var course = await _unitOfWork.Courses
                .Include(c => c.TargetLevelLookup)
                .FirstOrDefaultAsync(c => c.CourseId == dto.CourseId && !c.IsDeleted);
            if (course == null)
                throw new Exceptions.NotFoundException("Course not found", "Course", dto.CourseId);
            
            // Check level requirement: user.LevelId must be >= course.TargetLevelId
            if (course.TargetLevelId.HasValue)
            {
                // gọi ra cái level của course
                var courseLevel = course.TargetLevelId.Value;
                if (!user.LevelId.HasValue)
                {
                    throw new InvalidOperationException("Bạn cần cập nhật Level trước khi enroll vào khóa học này.");
                }
                //kiểm tra xem level của user có đủ để enroll vào course hay không
                if (user.LevelId.Value < courseLevel)
                {
                    // chuẩn bị thông tin level để ném ra exception
                    var userLevelName = user.LevelLookup?.Name ?? "Unknown";
                    var courseLevelName = course.TargetLevelLookup?.Name ?? course.TargetLevel ?? "Unknown";
                    
                    // nếu không đủ thì ném ra exception với message rõ ràng
                    throw new Exceptions.InsufficientLevelException(
                        $"Your current level ({userLevelName}) is lower than the required level ({courseLevelName})",
                        userLevelName,
                        courseLevelName
                    );
                }
            }

            // Check if enrollment already exists
            // kiểm tra xem user đã enroll vào course này chưa = cách tìm trong bảng Enrollment, dựa trên userId và CourseId đã được truyền vào ở đầu

            var existingEnrollment = await _unitOfWork.Enrollments
                .FirstOrDefaultAsync(e => e.UserId == dto.UserId && e.CourseId == dto.CourseId && !e.IsDeleted);

            if (existingEnrollment != null)
                throw new Exceptions.DuplicateException("User is already enrolled in this course", "Enrollment", "UserId, CourseId", new { dto.UserId, dto.CourseId });

            // Validation: Employee có active assignment thì chỉ được enroll courses trong assigned learning paths
            //Đoạn if này chỉ dành cho learning path assignment
            if (user.HasActiveAssignment)
            {
                // Check lại để chắc chắn (tránh race condition)
                var assignedEnrollments = await _unitOfWork.LearningPathEnrollments
                    .GetQueryable()
                    .Where(e => e.UserId == dto.UserId 
                             && e.EnrollmentType == "assigned"
                             && e.Status != "Completed"
                             && !e.IsDeleted)
                    .Select(e => e.LearningPathId)
                    .ToListAsync();

                if (assignedEnrollments.Any())
                {
                    // Check xem course có trong assigned learning paths không
                    var courseInAssignedPaths = await _unitOfWork.LearningPathItems
                        .GetQueryable()
                        .AnyAsync(lpi => assignedEnrollments.Contains(lpi.LearningPathId) 
                                      && lpi.CourseId == dto.CourseId
                                      && !lpi.Course.IsDeleted);

                    if (!courseInAssignedPaths)
                    {
                        throw new InvalidOperationException(
                            "You have active learning path assignments. You can only enroll in courses from your assigned learning paths. Please complete your assignments first.");
                    }
                }
                else
                {
                    // Đồng bộ lại field nếu bị lệch
                    user.HasActiveAssignment = false;
                    await _unitOfWork.Users.UpdateAsync(user);
                }
            }


            // tạo enrollment mới
            var enrollment = _mapper.Map<Enrollment>(dto);
            enrollment.Status = "InProgress";
            var startedAt = DateTime.UtcNow.AddHours(7);
            enrollment.StartedAt = startedAt;
            
            // Tính deadline tự động: StartedAt + Duration của course (nếu có)
            // Nếu course không có Duration, tính dựa trên tổng duration của tất cả sub-lessons
            if (course.Duration.HasValue && course.Duration.Value > 0)
            {
                enrollment.Deadline = startedAt.AddDays(course.Duration.Value); // cái này sẽ cộng theo ngày
            }
            // vì đã bắt buộc phải nhập duration khi tạo course rồi nên đoạn else này hiếm khi dùng( gần như là không dùng bao giờ)
            else
            {
                // Nếu course không có Duration, tính từ tổng duration của sub-lessons
                var lessons = await _unitOfWork.Lessons.FindAsync(l => l.CourseId == course.CourseId && !l.IsDeleted);
                var allSubLessons = new List<SubLesson>();
                foreach (var lesson in lessons)
                {
                    var subLessons = await _unitOfWork.SubLessons.FindAsync(sl => sl.LessonId == lesson.LessonId && !sl.IsDeleted);
                    allSubLessons.AddRange(subLessons);
                }
                
                var totalDurationSeconds = allSubLessons.Sum(sl => sl.Duration);
                // Chuyển từ giây sang ngày (làm tròn lên)
                // Giả sử 1 ngày = 8 giờ học = 28800 giây
                // Hoặc có thể tính dựa trên số giờ học thực tế
                if (totalDurationSeconds > 0)
                {
                    // Tính số ngày: tổng giây / (8 giờ * 3600 giây/giờ) = tổng giây / 28800
                    // Làm tròn lên để đảm bảo có đủ thời gian
                    var daysFromContent = (int)Math.Ceiling(totalDurationSeconds / 28800.0);
                    // Tối thiểu 7 ngày, tối đa 365 ngày
                    var finalDays = Math.Max(7, Math.Min(365, daysFromContent));
                    enrollment.Deadline = startedAt.AddDays(finalDays);
                }
                else
                {
                    // Nếu không có sub-lessons, set deadline mặc định là 30 ngày
                    enrollment.Deadline = startedAt.AddDays(30);
                }
            }
            
            enrollment.CreatedAt = DateTime.UtcNow;

            await _unitOfWork.Enrollments.AddAsync(enrollment);
            await _unitOfWork.SaveChangesAsync();

            // Tự động tạo LearningProgress khi tạo Enrollment để đảm bảo đồng bộ dữ liệu
            // đồng thời tạo ra cái LearningProgress với ProgressPct = 0 và Status = "InProgress" để đồng bộ với Enrollment.Status
            var existingProgress = await _unitOfWork.LearningProgresses
                .FirstOrDefaultAsync(p => p.UserId == dto.UserId && p.CourseId == dto.CourseId && !p.IsDeleted);
            
            //
            if (existingProgress == null)
            {
                var learningProgress = new Domain.Entities.LearningProgress
                {
                    UserId = dto.UserId,
                    CourseId = dto.CourseId,
                    ProgressPct = 0,
                    Status = "InProgress", // Khi đã enroll thì status là "InProgress" để đồng bộ với Enrollment.Status
                    LastAccessedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };
                await _unitOfWork.LearningProgresses.AddAsync(learningProgress);
                await _unitOfWork.SaveChangesAsync();
            }

            // reload with user & course info
            var created = await _unitOfWork.Enrollments
                .Include(e => e.User)
                .Include(e => e.Course)
                .FirstAsync(e => e.EnrollmentId == enrollment.EnrollmentId);

            return _mapper.Map<EnrollmentDto>(created);
        }

        public async Task<EnrollmentDto?> UpdateEnrollmentProgressAsync(int id, UpdateEnrollmentDto dto)
        {
            var enrollment = await _unitOfWork.Enrollments
                .Include(e => e.Course)
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.EnrollmentId == id);

            if (enrollment == null)
                return null;

            enrollment.ProgressPct = dto.ProgressPct;
            if (dto.Deadline.HasValue)
            {
                enrollment.Deadline = dto.Deadline;
            }

            // Không ghi đè status "Failed" - nếu đã fail quiz thì giữ nguyên "Failed"
            if (enrollment.Status != "Failed")
            {
                if (dto.ProgressPct >= 100)
                {
                    enrollment.Status = "Completed";
                    enrollment.CompletedAt = DateTime.UtcNow;
                }
                else
                {
                    enrollment.Status = "InProgress";
                    enrollment.CompletedAt = null;
                }
            }

            enrollment.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.Enrollments.UpdateAsync(enrollment);
            await _unitOfWork.SaveChangesAsync();

            var updated = await _unitOfWork.Enrollments
                .Include(e => e.User)
                .Include(e => e.Course)
                .FirstAsync(e => e.EnrollmentId == enrollment.EnrollmentId);

            return _mapper.Map<EnrollmentDto>(updated);
        }

        public async Task<bool> DeleteEnrollmentAsync(int id)
        {
            var enrollment = await _unitOfWork.Enrollments.FindAsync(e => e.EnrollmentId == id);
            if (!enrollment.Any())
                return false;

            await _unitOfWork.Enrollments.DeleteAsync(enrollment.First());
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<UserEnrolledCourseDto>> GetEnrollmentsByUserIdAsync(int userId)
        {
            var enrollments = await _unitOfWork.Enrollments
                .Include(e => e.Course)
                .Where(e => e.UserId == userId && !e.IsDeleted)
                .OrderByDescending(e => e.StartedAt)
                .ToListAsync();

            // Kiểm tra deadline và tự động chuyển sang "Failed" nếu quá deadline
            foreach (var enrollment in enrollments)
            {
                await CheckAndUpdateDeadlineStatusAsync(enrollment.UserId, enrollment.CourseId);
            }

            // Reload enrollments sau khi có thể đã được update
            enrollments = await _unitOfWork.Enrollments
                .Include(e => e.Course)
                .Where(e => e.UserId == userId && !e.IsDeleted)
                .OrderByDescending(e => e.StartedAt)
                .ToListAsync();

            return enrollments.Select(e => new UserEnrolledCourseDto
            {
                CourseId = e.CourseId,
                CourseName = e.Course.Name,
                StartedAt = e.StartedAt,
                Deadline = e.Deadline,
                ProgressPct = e.ProgressPct
            });
        }

        /// <summary>
        /// Kiểm tra deadline và tự động chuyển sang "Failed" nếu quá deadline mà chưa học xong
        /// </summary>
        private async Task CheckAndUpdateDeadlineStatusAsync(int userId, int courseId)
        {
            var enrollment = await _unitOfWork.Enrollments
                .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId && !e.IsDeleted);
            
            if (enrollment == null) return;

            // Chỉ check nếu có deadline và deadline đã qua
            if (!enrollment.Deadline.HasValue) return;
            
            var now = DateTime.UtcNow.AddHours(7);
            if (now <= enrollment.Deadline.Value) return;

            // Chỉ chuyển sang "Failed" nếu chưa completed và chưa failed
            // Lưu ý: Khi đạt 100% nhưng chưa pass quiz, status là "InProgress" (không phải "Completed")
            // Nên vẫn cần check deadline và set "Failed" nếu quá deadline
            if (enrollment.Status == "Completed" || enrollment.Status == "Failed") return;
            
            // Không cần check progress >= 100% nữa vì:
            // - Nếu đạt 100% nhưng chưa pass quiz → status là "InProgress" → vẫn cần check deadline
            // - Nếu đã pass quiz → status là "Completed" → đã return ở trên

            // Cập nhật Enrollment status
            enrollment.Status = "Failed";
            enrollment.UpdatedAt = now;
            await _unitOfWork.Enrollments.UpdateAsync(enrollment);

            // Cập nhật LearningProgress status
            var courseProgress = await _unitOfWork.LearningProgresses
                .FirstOrDefaultAsync(p => p.UserId == userId && p.CourseId == courseId && !p.IsDeleted);
            
            if (courseProgress != null)
            {
                courseProgress.Status = "Failed";
                courseProgress.UpdatedAt = now;
                await _unitOfWork.LearningProgresses.UpdateAsync(courseProgress);
            }

            await _unitOfWork.SaveChangesAsync();
        }

    }
}
