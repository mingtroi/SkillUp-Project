using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SkillUp.Application.DTOs;
using SkillUp.Application.Interfaces;
using SkillUp.Domain.Entities;
using System.Linq;
using System;
using System.Collections.Generic;

namespace SkillUp.Application.Services
{
    public class ProgressService : IProgressService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILearningPathEnrollmentService? _learningPathEnrollmentService;

        public ProgressService(IUnitOfWork unitOfWork, IMapper mapper, ILearningPathEnrollmentService? learningPathEnrollmentService = null)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _learningPathEnrollmentService = learningPathEnrollmentService;
        }

        public async Task<CourseProgressDto> GetCourseProgressAsync(int userId, int courseId)
        {
            var progress = await _unitOfWork.LearningProgresses
                .FirstOrDefaultAsync(p => p.UserId == userId && p.CourseId == courseId);

            if (progress == null)
            {
                return new CourseProgressDto
                {
                    UserId = userId,
                    CourseId = courseId,
                    ProgressPct = 0,
                    Status = "NotStarted",
                    LastAccessedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };
            }

            return _mapper.Map<CourseProgressDto>(progress);
        }

        public async Task<CourseProgressDto> UpsertCourseProgressAsync(int userId, int courseId, UpdateCourseProgressRequest request)
        {
            _ = request; // API input giữ nguyên chữ ký nhưng bị bỏ qua để chống chỉnh tay

            var course = await _unitOfWork.Courses.GetByIdAsync(courseId);
            if (course == null || course.IsDeleted)
            {
                throw new InvalidOperationException("Khóa học không tồn tại");
            }

            // Lấy enrollment để kiểm tra xem có failed do deadline không
            var enrollment = await _unitOfWork.Enrollments
                .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId && !e.IsDeleted);
            
            var isFailedByDeadline = false;
            if (enrollment != null && enrollment.Status == "Failed")
            {
                var now = DateTime.UtcNow.AddHours(7);
                if (enrollment.Deadline.HasValue && now > enrollment.Deadline.Value)
                {
                    isFailedByDeadline = true;
                }
            }

            var (calculatedPct, calculatedStatus) = await CalculateCourseProgressFromLessonsAsync(userId, courseId);

            var progress = await _unitOfWork.LearningProgresses
                .FirstOrDefaultAsync(p => p.UserId == userId && p.CourseId == courseId);

            var isNewProgress = progress == null;
            if (isNewProgress)
            {
                progress = new LearningProgress
                {
                    UserId = userId,
                    CourseId = courseId,
                    CreatedAt = DateTime.UtcNow
                };
                await _unitOfWork.LearningProgresses.AddAsync(progress);
            }

            progress!.ProgressPct = calculatedPct;
            
            // Logic mới: 
            // - Đạt 100% (chưa làm quiz) → "InProgress" (không phải "Completed")
            // - Chỉ chuyển "Completed" khi pass quiz (xử lý trong QuizService)
            // - Quá deadline → "Failed" (xử lý trong CheckAndUpdateDeadlineStatusAsync)
            // - Fail quiz → "Failed" (xử lý trong QuizService)
            if (isFailedByDeadline)
            {
                // Failed do deadline - luôn giữ status "Failed"
                progress.Status = "Failed";
            }
            else if (progress.Status == "Failed")
            {
                // Giữ nguyên "Failed" nếu đã failed (do quiz hoặc deadline)
                // Không thay đổi status
            }
            else if (progress.Status == "Completed")
            {
                // Giữ nguyên "Completed" nếu đã completed (do pass quiz)
                // Không thay đổi status
            }
            else
            {
                // Cập nhật status dựa trên progress (có thể là "InProgress" hoặc "NotStarted")
                // Ngay cả khi đạt 100%, vẫn là "InProgress" cho đến khi pass quiz
                progress.Status = calculatedPct >= 100 ? "InProgress" : calculatedStatus;
            }
            progress.LastAccessedAt = DateTime.UtcNow;
            progress.UpdatedAt = DateTime.UtcNow;

            // Reload enrollment để có thông tin mới nhất
            enrollment = await _unitOfWork.Enrollments.FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId);
            if (enrollment != null)
            {
                enrollment.ProgressPct = progress.ProgressPct;
                
                // Kiểm tra lại xem có failed do deadline không
                var now = DateTime.UtcNow.AddHours(7);
                var isFailedByDeadlineCheck = enrollment.Status == "Failed" && 
                                             enrollment.Deadline.HasValue && 
                                             now > enrollment.Deadline.Value;
                
                // Đồng bộ status từ LearningProgress
                // Nếu failed do deadline: luôn giữ "Failed"
                // Nếu không phải failed do deadline: đồng bộ status từ LearningProgress
                if (isFailedByDeadlineCheck)
                {
                    enrollment.Status = "Failed";
                }
                else if (progress.Status == "Completed")
                {
                    enrollment.Status = "Completed";
                }
                else if (progress.Status == "Failed")
                {
                    enrollment.Status = "Failed";
                }
                else if (progress.ProgressPct > 0)
                {
                    // Chỉ cập nhật thành "InProgress" nếu Enrollment.Status không phải "Failed"
                    if (enrollment.Status != "Failed")
                    {
                        enrollment.Status = "InProgress";
                    }
                }
                // Nếu ProgressPct = 0 và status không phải Failed/Completed, giữ nguyên enrollment.Status
                
                enrollment.UpdatedAt = DateTime.UtcNow;
            }

            await _unitOfWork.SaveChangesAsync();
            return _mapper.Map<CourseProgressDto>(progress);
        }

        public async Task<LessonProgressDto> GetLessonProgressAsync(int userId, int lessonId)
        {
            var lesson = await _unitOfWork.Lessons.GetByIdAsync(lessonId);
            if (lesson == null || lesson.IsDeleted)
            {
                throw new InvalidOperationException("Lesson không tồn tại");
            }

            var progress = await _unitOfWork.LessonProgresses
                .FirstOrDefaultAsync(p => p.UserId == userId && p.LessonId == lessonId);

            if (progress != null)
            {
                return _mapper.Map<LessonProgressDto>(progress);
            }

            var totalSubLessons = await _unitOfWork.SubLessons.CountAsync(sl => sl.LessonId == lessonId && !sl.IsDeleted);
            var completedSubLessons = await _unitOfWork.SubLessonProgresses
                .CountAsync(slp => slp.UserId == userId && slp.LessonId == lessonId && slp.IsCompleted);

            var pct = CalculatePercentage(completedSubLessons, totalSubLessons);
            return new LessonProgressDto
            {
                UserId = userId,
                LessonId = lessonId,
                CourseId = lesson.CourseId,
                CompletedSubLessons = completedSubLessons,
                TotalSubLessons = totalSubLessons,
                ProgressPct = pct,
                Status = ResolveStatus(pct),
                LastAccessedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };
        }

        public async Task<SubLessonProgressDto> GetSubLessonProgressAsync(int userId, int subLessonId)
        {
            var subLesson = await _unitOfWork.SubLessons.GetByIdAsync(subLessonId);
            if (subLesson == null || subLesson.IsDeleted)
            {
                throw new InvalidOperationException("Sub-lesson không tồn tại");
            }

            var lesson = await _unitOfWork.Lessons.GetByIdAsync(subLesson.LessonId);
            if (lesson == null || lesson.IsDeleted)
            {
                throw new InvalidOperationException("Lesson không tồn tại");
            }

            var progress = await _unitOfWork.SubLessonProgresses
                .FirstOrDefaultAsync(p => p.UserId == userId && p.SubLessonId == subLessonId);

            if (progress != null)
            {
                return _mapper.Map<SubLessonProgressDto>(progress);
            }

            return new SubLessonProgressDto
            {
                UserId = userId,
                SubLessonId = subLessonId,
                LessonId = lesson.LessonId,
                CourseId = lesson.CourseId,
                IsCompleted = false,
                LastAccessedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };
        }

        public async Task<LearningProgressSnapshotDto> UpdateSubLessonProgressAsync(int userId, int subLessonId, UpdateSubLessonProgressRequest request)
        {
            var subLesson = await _unitOfWork.SubLessons.GetByIdAsync(subLessonId);
            if (subLesson == null || subLesson.IsDeleted)
            {
                throw new InvalidOperationException("Sub-lesson không tồn tại");
            }

            var lesson = await _unitOfWork.Lessons.GetByIdAsync(subLesson.LessonId);
            if (lesson == null || lesson.IsDeleted)
            {
                throw new InvalidOperationException("Lesson không tồn tại");
            }

            var course = await _unitOfWork.Courses.GetByIdAsync(lesson.CourseId);
            if (course == null || course.IsDeleted)
            {
                throw new InvalidOperationException("Course không tồn tại");
            }

            // Lấy enrollment để kiểm tra xem có failed do deadline không (để giữ status "Failed")
            var enrollment = await _unitOfWork.Enrollments
                .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == course.CourseId && !e.IsDeleted);

            var subLessonsInLesson = await _unitOfWork.SubLessons
                .FindAsync(sl => sl.LessonId == lesson.LessonId && !sl.IsDeleted);
            var lessonSubLessonIds = subLessonsInLesson.Select(sl => sl.Id).ToList();

            var lessonProgresses = (await _unitOfWork.LessonProgresses
                .FindAsync(lp => lp.UserId == userId && lp.CourseId == course.CourseId))
                .ToDictionary(lp => lp.LessonId);

            var subLessonProgress = await _unitOfWork.SubLessonProgresses
                .FirstOrDefaultAsync(slp => slp.UserId == userId && slp.SubLessonId == subLessonId);

            var isNewSubLessonProgress = subLessonProgress == null;
            if (isNewSubLessonProgress)
            {
                subLessonProgress = new SubLessonProgress
                {
                    UserId = userId,
                    SubLessonId = subLessonId,
                    LessonId = lesson.LessonId,
                    CourseId = course.CourseId,
                    CreatedAt = DateTime.UtcNow
                };
            }

            subLessonProgress!.IsCompleted = request.IsCompleted;
            subLessonProgress.CompletedAt = request.IsCompleted ? DateTime.UtcNow : null;
            subLessonProgress.LastAccessedAt = DateTime.UtcNow;
            subLessonProgress.UpdatedAt = DateTime.UtcNow;

            if (isNewSubLessonProgress)
            {
                await _unitOfWork.SubLessonProgresses.AddAsync(subLessonProgress);
            }
            else
            {
                await _unitOfWork.SubLessonProgresses.UpdateAsync(subLessonProgress);
            }

            var lessonProgress = await _unitOfWork.LessonProgresses
                .FirstOrDefaultAsync(lp => lp.UserId == userId && lp.LessonId == lesson.LessonId);

            var userSubLessonProgresses = await _unitOfWork.SubLessonProgresses
                .FindAsync(slp => slp.UserId == userId && slp.LessonId == lesson.LessonId);

            var completedSubLessons = userSubLessonProgresses
                .Where(slp => slp.IsCompleted && lessonSubLessonIds.Contains(slp.SubLessonId))
                .Count();

            var totalSubLessons = lessonSubLessonIds.Count;
            var lessonPct = CalculatePercentage(completedSubLessons, totalSubLessons);

            var isNewLessonProgress = lessonProgress == null;
            if (isNewLessonProgress)
            {
                lessonProgress = new LessonProgress
                {
                    UserId = userId,
                    LessonId = lesson.LessonId,
                    CourseId = course.CourseId,
                    CreatedAt = DateTime.UtcNow
                };
            }

            lessonProgress!.CompletedSubLessons = completedSubLessons;
            lessonProgress.TotalSubLessons = totalSubLessons;
            lessonProgress.ProgressPct = lessonPct;
            lessonProgress.Status = ResolveStatus(lessonPct);
            lessonProgress.LastAccessedAt = DateTime.UtcNow;
            lessonProgress.UpdatedAt = DateTime.UtcNow;

            if (isNewLessonProgress)
            {
                await _unitOfWork.LessonProgresses.AddAsync(lessonProgress);
            }
            else
            {
                await _unitOfWork.LessonProgresses.UpdateAsync(lessonProgress);
            }

            lessonProgresses[lesson.LessonId] = lessonProgress;

            var courseLessons = await _unitOfWork.Lessons
                .FindAsync(l => l.CourseId == course.CourseId && !l.IsDeleted);
            var totalLessons = courseLessons.Count();

            decimal totalLessonPct = 0;
            foreach (var l in courseLessons)
            {
                if (lessonProgresses.TryGetValue(l.LessonId, out var lp))
                {
                    totalLessonPct += lp.ProgressPct;
                }
                else
                {
                    // Lesson chưa học → ProgressPct = 0%
                    totalLessonPct += 0;
                }
            }

            var coursePct = totalLessons == 0 ? 0 : Math.Round(totalLessonPct / totalLessons, 2);

            var courseProgress = await _unitOfWork.LearningProgresses
                .FirstOrDefaultAsync(cp => cp.UserId == userId && cp.CourseId == course.CourseId);

            var isNewCourseProgress = courseProgress == null;
            if (isNewCourseProgress)
            {
                courseProgress = new LearningProgress
                {
                    UserId = userId,
                    CourseId = course.CourseId,
                    CreatedAt = DateTime.UtcNow
                };
            }

            courseProgress!.ProgressPct = coursePct;
            
            // Kiểm tra xem có failed do deadline không
            var isFailedByDeadline = false;
            if (enrollment != null && enrollment.Status == "Failed")
            {
                var now = DateTime.UtcNow.AddHours(7);
                if (enrollment.Deadline.HasValue && now > enrollment.Deadline.Value)
                {
                    isFailedByDeadline = true;
                }
            }
            
            // Logic mới: 
            // - Đạt 100% (chưa làm quiz) → "InProgress" (không phải "Completed")
            // - Chỉ chuyển "Completed" khi pass quiz (xử lý trong QuizService)
            // - Quá deadline → "Failed" (xử lý trong CheckAndUpdateDeadlineStatusAsync)
            // - Fail quiz → "Failed" (xử lý trong QuizService)
            if (isFailedByDeadline)
            {
                // Failed do deadline - luôn giữ status "Failed"
                courseProgress.Status = "Failed";
            }
            else if (courseProgress.Status == "Failed")
            {
                // Giữ nguyên "Failed" nếu đã failed (do quiz hoặc deadline)
                // Không thay đổi status
            }
            else if (courseProgress.Status == "Completed")
            {
                // Giữ nguyên "Completed" nếu đã completed (do pass quiz)
                // Không thay đổi status
            }
            else
            {
                // Cập nhật status dựa trên progress (có thể là "InProgress" hoặc "NotStarted")
                // Ngay cả khi đạt 100%, vẫn là "InProgress" cho đến khi pass quiz
                courseProgress.Status = coursePct >= 100 ? "InProgress" : ResolveStatus(coursePct);
            }
            courseProgress.LastAccessedAt = DateTime.UtcNow;
            courseProgress.UpdatedAt = DateTime.UtcNow;

            if (isNewCourseProgress)
            {
                await _unitOfWork.LearningProgresses.AddAsync(courseProgress);
            }
            else
            {
                await _unitOfWork.LearningProgresses.UpdateAsync(courseProgress);
            }

            // Reload enrollment để có thông tin mới nhất và đồng bộ status
            enrollment = await _unitOfWork.Enrollments
                .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == course.CourseId);
            if (enrollment != null)
            {
                enrollment.ProgressPct = courseProgress.ProgressPct;
                
                // Kiểm tra xem có failed do deadline không
                var now = DateTime.UtcNow.AddHours(7);
                var isFailedByDeadlineCheck = enrollment.Status == "Failed" && 
                                             enrollment.Deadline.HasValue && 
                                             now > enrollment.Deadline.Value;
                
                // Đồng bộ status từ LearningProgress
                // Nếu failed do deadline: luôn giữ "Failed" (cả Enrollment và LearningProgress)
                // Nếu không phải failed do deadline: đồng bộ status từ LearningProgress
                if (isFailedByDeadlineCheck)
                {
                    // Failed do deadline - đảm bảo cả hai đều là "Failed"
                    enrollment.Status = "Failed";
                    courseProgress.Status = "Failed"; // Đảm bảo LearningProgress cũng là "Failed"
                    await _unitOfWork.LearningProgresses.UpdateAsync(courseProgress);
                }
                else if (courseProgress.Status == "Completed")
                {
                    enrollment.Status = "Completed";
                }
                else if (courseProgress.Status == "Failed")
                {
                    enrollment.Status = "Failed";
                }
                else if (courseProgress.ProgressPct > 0)
                {
                    // Chỉ cập nhật thành "InProgress" nếu Enrollment.Status không phải "Failed"
                    if (enrollment.Status != "Failed")
                    {
                        enrollment.Status = "InProgress";
                    }
                }
                // Nếu ProgressPct = 0 và status không phải Failed/Completed, giữ nguyên enrollment.Status
                
                enrollment.UpdatedAt = DateTime.UtcNow;
                await _unitOfWork.Enrollments.UpdateAsync(enrollment);
            }

            await _unitOfWork.SaveChangesAsync();

            // Trigger: Nếu course completed, check và update Learning Path status
            if (courseProgress.Status == "Completed" && _learningPathEnrollmentService != null)
            {
                try
                {
                    await _learningPathEnrollmentService.OnCourseCompletedAsync(userId, course.CourseId);
                }
                catch
                {
                    // Ignore errors để không ảnh hưởng đến flow chính
                }
            }

            return new LearningProgressSnapshotDto
            {
                Course = _mapper.Map<CourseProgressDto>(courseProgress),
                Lesson = _mapper.Map<LessonProgressDto>(lessonProgress),
                SubLesson = _mapper.Map<SubLessonProgressDto>(subLessonProgress)
            };
        }

        public async Task<LearningPathProgressSummary> GetLearningPathSummaryAsync(int userId, int learningPathId)
        {
            var lp = await _unitOfWork.LearningPaths.FirstOrDefaultAsync(x => x.LearningPathId == learningPathId);
            if (lp == null) throw new InvalidOperationException("Learning path not found");

            var items = await _unitOfWork.LearningPathItems
                .Include(i => i.Course)
                .Where(i => i.LearningPathId == learningPathId)
                .OrderBy(i => i.OrderIndex)
                .ToListAsync();

            var courseIds = items.Select(i => i.CourseId).ToList();

            var progressesEnum = await _unitOfWork.LearningProgresses
                .FindAsync(p => p.UserId == userId && courseIds.Contains(p.CourseId));
            var progresses = progressesEnum.ToList();

            var result = new LearningPathProgressSummary
            {
                LearningPathId = learningPathId,
                LearningPathName = lp.Name,
                Courses = items.Select(i =>
                {
                    var p = progresses.FirstOrDefault(x => x.CourseId == i.CourseId);
                    var pct = p?.ProgressPct ?? 0;
                    return new LearningPathCourseSummary
                    {
                        CourseId = i.CourseId,
                        CourseName = i.Course.Name,
                        ProgressPct = pct,
                        Completed = pct >= 100
                    };
                }).ToList()
            };

            return result;
        }

        private static decimal CalculatePercentage(decimal completed, decimal total)
        {
            if (total <= 0) return 0;
            return Math.Round(Math.Clamp(completed / total * 100, 0, 100), 2);
        }

        private static string ResolveStatus(decimal pct)
        {
            if (pct >= 100) return "Completed";
            if (pct > 0) return "InProgress";
            return "NotStarted";
        }

        private async Task<(decimal ProgressPct, string Status)> CalculateCourseProgressFromLessonsAsync(int userId, int courseId)
        {
            var lessons = (await _unitOfWork.Lessons
                    .FindAsync(l => l.CourseId == courseId && !l.IsDeleted))
                .ToList();

            if (!lessons.Any())
            {
                return (0, "NotStarted");
            }

            var lessonProgressLookup = (await _unitOfWork.LessonProgresses
                    .FindAsync(lp => lp.UserId == userId && lp.CourseId == courseId))
                .ToDictionary(lp => lp.LessonId, lp => lp);

            decimal totalLessonPct = 0;

            foreach (var lesson in lessons)
            {
                if (lessonProgressLookup.TryGetValue(lesson.LessonId, out var lessonProgress))
                {
                    totalLessonPct += lessonProgress.ProgressPct;
                    continue;
                }

                var totalSubLessons = await _unitOfWork.SubLessons.CountAsync(sl => sl.LessonId == lesson.LessonId && !sl.IsDeleted);
                if (totalSubLessons == 0)
                {
                    continue;
                }

                var completedSubLessons = await _unitOfWork.SubLessonProgresses
                    .CountAsync(slp => slp.UserId == userId && slp.LessonId == lesson.LessonId && slp.IsCompleted);

                totalLessonPct += CalculatePercentage(completedSubLessons, totalSubLessons);
            }

            var coursePct = Math.Round(totalLessonPct / lessons.Count, 2);
            return (coursePct, ResolveStatus(coursePct));
        }
    }
}


