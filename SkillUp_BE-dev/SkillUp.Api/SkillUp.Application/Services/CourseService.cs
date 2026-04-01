using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SkillUp.Application.DTOs;
using SkillUp.Application.Interfaces;
using SkillUp.Domain.Constants;
using SkillUp.Domain.Entities;
using AutoMapper;
using EllipticCurve;

namespace SkillUp.Application.Services
{
    public class CourseService : ICourseService
    {
        private static readonly HashSet<string> AllowedStatuses =
            CourseStatuses.All.ToHashSet(StringComparer.OrdinalIgnoreCase);
        private readonly IUnitOfWork _unitOfWork;
        private readonly IConfiguration _configuration;
        private readonly IMapper _mapper;

        public CourseService(IUnitOfWork unitOfWork, IConfiguration configuration, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _configuration = configuration;
            _mapper = mapper;
        }
        public async Task<IEnumerable<CourseDto>> GetAllCoursesAsync()
        {
            // Lấy course kèm lesson và TargetLevelLookup
            var courses = await _unitOfWork.Courses
                .Include(c => c.Lessons.Where(l => !l.IsDeleted))
                .Include(c => c.TargetLevelLookup)
                .Where(c => !c.IsDeleted && c.Status != CourseStatuses.Draft)
                .OrderByDescending(c => c.UpdatedAt)
                .ToListAsync();

            var result = new List<CourseDto>();

            foreach (var course in courses)
            {
                var dto = await MapToCourseDtoAsync(course, includeLessons: true);
                result.Add(dto);
            }

            return result;
        }
        public async Task<IEnumerable<CourseForManagementDto>> GetAllCoursesForManagerAsync()
        {
            // Lấy course kèm lesson và TargetLevelLookup
            var courses = await _unitOfWork.Courses
                .Include(c => c.Lessons.Where(l => !l.IsDeleted))
                .Include(c => c.TargetLevelLookup)
                .Where(c => !c.IsDeleted && c.Status != CourseStatuses.Draft)
                .OrderByDescending(c => c.UpdatedAt)
                .ToListAsync();

            var result = new List<CourseForManagementDto>();

            foreach (var course in courses)
            {
                var dto = await MapToCourseForManagementDtoAsync(course);
                result.Add(dto);
            }

            return result;
        }


        public async Task<CourseDto?> GetCourseByIdAsync(int id, int? userId = null)
        {
            var course = await _unitOfWork.Courses
                .GetQueryable()
                .Include(c => c.TargetLevelLookup)
                .FirstOrDefaultAsync(c => c.CourseId == id && !c.IsDeleted);
            if (course == null) return null;

            return await MapToCourseDtoAsync(course, includeLessons: true, userId: userId);
        }

        public async Task<CourseDto> CreateCourseAsync(CreateCourseDto dto)
        {
            // Validate CreatedBy
            if (dto.CreatedBy <= 0)
            {
                throw new InvalidOperationException("CreatedBy phải lớn hơn 0");
            }

            if (!dto.CourseTypeId.HasValue || dto.CourseTypeId.Value <= 0)
            {
                throw new InvalidOperationException("CourseTypeId cannot be null");
            }

            if (!dto.TargetLevelId.HasValue || dto.TargetLevelId.Value <= 0)
            {
                throw new InvalidOperationException("TargetLevelId cannot be null");
            }

            var (courseTypeId, courseTypeName) = await ResolveCourseTypeAsync(dto.CourseTypeId);
            var (levelId, levelName) = await ResolveUserLevelAsync(dto.TargetLevelId);

            var course = new Course
            {
                Name = dto.Name,
                Description = dto.Description,
                CourseType = courseTypeName,
                CourseTypeId = courseTypeId,
                TargetLevel = levelName,
                TargetLevelId = levelId,
                Duration = dto.Duration,
                ImageUrl = dto.ImageUrl,
                Status = "Draft",
                CreatedAt = DateTime.UtcNow.AddHours(7),
                UpdatedAt = DateTime.UtcNow.AddHours(7),
                CreatedBy = dto.CreatedBy,
                IsDeleted = false
            };

            await _unitOfWork.Courses.AddAsync(course);
            await _unitOfWork.SaveChangesAsync();

            return await MapToCourseDtoAsync(course);
        }

        public async Task<CourseDto?> UpdateCourseAsync(int id, UpdateCourseDto dto)
        {
            var course = await _unitOfWork.Courses.GetByIdAsync(id);
            if (course == null || course.IsDeleted) return null;

            if (dto.Name != null)
            {
                if (string.IsNullOrWhiteSpace(dto.Name))
                {
                    throw new InvalidOperationException("Tên khóa học không được để trống");
                }
                course.Name = dto.Name.Trim();
            }

            if (dto.Description != null)
            {
                course.Description = string.IsNullOrWhiteSpace(dto.Description)
                    ? null
                    : dto.Description.Trim();
            }
            if (dto.CourseTypeId.HasValue)
            {
                if (dto.CourseTypeId.Value <= 0)
                {
                    course.CourseTypeId = null;
                    course.CourseType = null;
                }
                else
                {
                    var (courseTypeId, courseTypeName) = await ResolveCourseTypeAsync(dto.CourseTypeId);
                    course.CourseTypeId = courseTypeId;
                    course.CourseType = courseTypeName;
                }
            }

            if (dto.TargetLevelId.HasValue)
            {
                if (dto.TargetLevelId.Value <= 0)
                {
                    course.TargetLevelId = null;
                    course.TargetLevel = null;
                }
                else
                {
                    var (levelId, levelName) = await ResolveUserLevelAsync(dto.TargetLevelId);
                    course.TargetLevelId = levelId;
                    course.TargetLevel = levelName;
                }
            }

            if (dto.Status != null)
            {
                if (string.IsNullOrWhiteSpace(dto.Status))
                {
                    throw new InvalidOperationException("Status không hợp lệ");
                }
                var normalizedStatus = dto.Status.Trim();
                if (!AllowedStatuses.Contains(normalizedStatus))
                {
                    throw new InvalidOperationException($"Status '{dto.Status}' không hợp lệ");
                }

                // Workflow validation: Kiểm tra transition hợp lệ
                var currentStatus = course.Status;
                
                // 1. Draft không được phép approve/reject trực tiếp, phải qua Pending
                if (currentStatus.Equals(CourseStatuses.Draft, StringComparison.OrdinalIgnoreCase) &&
                    (normalizedStatus == CourseStatuses.Approved || normalizedStatus == CourseStatuses.Rejected))
                {
                    throw new InvalidOperationException("Không thể approve/reject course đang ở trạng thái Draft. Course phải được submit (chuyển sang Pending) trước.");
                }

                // 2. Rejected không được phép chuyển trực tiếp sang Approved, phải qua Pending
                if (currentStatus.Equals(CourseStatuses.Rejected, StringComparison.OrdinalIgnoreCase) && 
                    normalizedStatus == CourseStatuses.Approved)
                {
                    throw new InvalidOperationException("Không thể approve course đang ở trạng thái Rejected. Course phải được submit lại (chuyển sang Pending) trước.");
                }

                // 3. Chỉ cho phép approve/reject từ Pending hoặc Approved
                if ((normalizedStatus == CourseStatuses.Approved || normalizedStatus == CourseStatuses.Rejected) &&
                    !currentStatus.Equals(CourseStatuses.Pending, StringComparison.OrdinalIgnoreCase) && 
                    !currentStatus.Equals(CourseStatuses.Approved, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"Không thể cập nhật status từ '{currentStatus}' sang '{normalizedStatus}'. Chỉ có thể approve/reject course đang ở trạng thái Pending hoặc Approved.");
                }

                course.Status = normalizedStatus;
                
                // Xử lý RejectionReason
                if (normalizedStatus == CourseStatuses.Rejected)
                {
                    // Khi reject, lưu rejection reason nếu có
                    if (!string.IsNullOrWhiteSpace(dto.RejectionReason))
                    {
                        course.RejectionReason = dto.RejectionReason.Trim();
                    }
                }
                else if (normalizedStatus == CourseStatuses.Approved)
                {
                    // Khi approved, xóa rejection reason
                    course.RejectionReason = null;
                }
                // Nếu chuyển về Draft, giữ nguyên RejectionReason hiện tại (không thay đổi) 
                // để lecturer biết lý do reject trước đó và có thể sửa lại
            }
            
            // Nếu chỉ cập nhật RejectionReason mà không cập nhật Status
            if (dto.RejectionReason != null && dto.Status == null)
            {
                if (course.Status == CourseStatuses.Rejected)
                {
                    course.RejectionReason = string.IsNullOrWhiteSpace(dto.RejectionReason) 
                        ? null 
                        : dto.RejectionReason.Trim();
                }
            }

            if (dto.Duration.HasValue)
            {
                course.Duration = dto.Duration;
            }

            // Update ImageUrl only if provided (not null and not empty)
            // This allows updating image or keeping existing image
            if (!string.IsNullOrWhiteSpace(dto.ImageUrl))
            {
                course.ImageUrl = dto.ImageUrl;
            }

            course.UpdatedAt = DateTime.UtcNow.AddHours(7);

            await _unitOfWork.Courses.UpdateAsync(course);
            await _unitOfWork.SaveChangesAsync();

            return await MapToCourseDtoAsync(course);
        }

        //hàm xóa mềm course
        public async Task<bool> DeleteCourseAsync(int id)
        {
            // tìm kiếm course theo id
            var course = await _unitOfWork.Courses.GetByIdAsync(id);
            if (course == null || course.IsDeleted) return false;

            //update cái trường IsDeleted của course đấy thành true
            course.IsDeleted = true;
            course.UpdatedAt = DateTime.UtcNow.AddHours(7);

            //xóa thành công
            await _unitOfWork.Courses.UpdateAsync(course);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<IEnumerable<CourseDto>> GetCoursesByCreatorAsync(int creatorUserId)
        {
            var allCourses = await _unitOfWork.Courses.GetAllAsync();
            var courses = allCourses
                .Where(c => !c.IsDeleted && c.CreatedBy == creatorUserId)
                .ToList();

            var result = new List<CourseDto>();
            foreach (var course in courses)
            {
                result.Add(await MapToCourseDtoAsync(course, includeLessons: true));
            }
            return result;
        }

        public async Task<IEnumerable<CourseDto>> GetCoursesByUserEnrollmentAsync(int userId)
        {
            // Get enrollments for the user, join to courses, exclude deleted
            var enrollments = await _unitOfWork.Enrollments
                .GetQueryable()
                .Include(e => e.Course)
                .ThenInclude(c => c.Lessons)
                .Where(e => e.UserId == userId && !e.IsDeleted && !e.Course.IsDeleted)
                .ToListAsync();

            var courses = enrollments
                .Select(e => e.Course)
                .Where(c => c != null)
                .Distinct()
                .ToList();

            var result = new List<CourseDto>();
            foreach (var course in courses)
            {
                // Truyền userId vào để set đúng IsEnrolled, Deadline, ProgressPct và progress của lessons
                result.Add(await MapToCourseDtoAsync(course, includeLessons: true, userId: userId));
            }
            return result;
        }

        //vì tìm các course mà user đã enroll vào nên => truyền id của user vào
        public async Task<IEnumerable<MyEnrolledCourseDto>> GetMyEnrolledCoursesAsync(int userId)
        {
            // Get enrollments for the user, join to courses, exclude deleted
            // lấy tất cả enrollment của user, bao gồm cả course
            var enrollments = await _unitOfWork.Enrollments
                .GetQueryable()
                .Include(e => e.Course)
                .Where(e => e.UserId == userId && !e.IsDeleted && !e.Course.IsDeleted)
                .ToListAsync();

            // được tạo ra để chứa các course( trong enrollment , đảm bảo không bị trùng lặp 
            // cái courseId ở đây là (số nguyên), không phải course objects nhé
            var courseIds = enrollments.Select(e => e.Course.CourseId).Distinct().ToList();

            // Lấy tất cả learning progress của user cho các course đã enroll và tạo ra 1 cái dictionary để hỗ trợ tra cứu
            // tìm tiến trình của người học thông qua userId và cái tiến trình đó phải !IsDeleted và courseId phải nằm trong courseIds
            var progressList = await _unitOfWork.LearningProgresses
            .FindAsync(lp => lp.UserId == userId && !lp.IsDeleted && courseIds.Contains(lp.CourseId));

            // tạo dictionary để tra cứu nhanh tiến trình học thông qua courseId là key và LearningProgress là value
            var progressLookup = progressList?.ToDictionary(lp => lp.CourseId, lp => lp)
                                 // tạo ra 1 dictionary rỗng nếu không có tiến trình học nào
                                 ?? new Dictionary<int, LearningProgress>();



            var result = new List<MyEnrolledCourseDto>();

            foreach (var enrollmentItem in enrollments)
            {
                //sử dụng course để lấy các thông tin của enrollmentItem
                // Lấy course từ enrollment
                var course = enrollmentItem.Course;
                if (course == null) continue;

                // Kiểm tra deadline và tự động chuyển sang "Failed" nếu quá deadline
                await CheckAndUpdateDeadlineStatusAsync(userId, course.CourseId);
                
                // Reload enrollment sau khi có thể đã được update
                var enrollment = await _unitOfWork.Enrollments
                    .FirstOrDefaultAsync(e => e.EnrollmentId == enrollmentItem.EnrollmentId && !e.IsDeleted);
                if (enrollment == null) continue;

                // Lấy thông tin người tạo course
                var createdByUser = await _unitOfWork.Users.GetByIdAsync(course.CreatedBy);
                var createdByName = createdByUser?.FullName ?? "Unknown";

                // Tính EndDate: StartDay + Duration
                DateTime? endDate = null;
                if (enrollment.StartedAt.HasValue && course.Duration.HasValue && course.Duration.Value > 0)
                {
                    endDate = enrollment.StartedAt.Value.AddDays(course.Duration.Value);
                }

                // Lấy progress nếu có (reload lại sau khi có thể đã update)
                var updatedProgress = await _unitOfWork.LearningProgresses
                    .FirstOrDefaultAsync(lp => lp.UserId == userId && lp.CourseId == course.CourseId && !lp.IsDeleted);
                
                decimal progressPct = 0m;
                if (updatedProgress != null)
                {
                    progressPct = Convert.ToDecimal(updatedProgress.ProgressPct);
                }

                // Xác định status: ưu tiên từ Enrollment.Status, sau đó từ LearningProgress.Status, cuối cùng tính từ ProgressPct
                string status = "NotStarted";
                
                // Ưu tiên 1: Lấy từ Enrollment.Status (có thể có "Failed" từ quiz hoặc deadline)
                if (!string.IsNullOrWhiteSpace(enrollment.Status))
                {
                    status = enrollment.Status;
                }
                // Ưu tiên 2: Lấy từ LearningProgress.Status
                else if (updatedProgress != null && !string.IsNullOrWhiteSpace(updatedProgress.Status))
                {
                    status = updatedProgress.Status;
                }
                // Ưu tiên 3: Tính từ ProgressPct
                else
                {
                    status = ResolveProgressStatus(progressPct);
                }
                
                result.Add(new MyEnrolledCourseDto
                {
                    CourseId = course.CourseId,
                    Name = course.Name,
                    Description = course.Description ?? string.Empty,
                    CourseTypeId = course.CourseTypeId,
                    TargetLevelId = course.TargetLevelId,
                    ProgressPct = progressPct,
                    Image = course.ImageUrl,
                    CreatedByName = createdByName,
                    StartDay = enrollment.StartedAt,
                    EndDate = endDate,
                    IsEnrolled = true, // Luôn true vì đây là API lấy courses đã enroll
                    Status = status
                });
            }

            return result;
        }

        public async Task<IEnumerable<LessonDto>> GetLessonsByCourseAsync(int courseId)
        {
            var lessons = await _unitOfWork.Lessons.FindAsync(l => l.CourseId == courseId && !l.IsDeleted);
            var lessonDtos = new List<LessonDto>();

            foreach (var lesson in lessons.OrderBy(l => l.OrderIndex))
            {
                var lessonDto = _mapper.Map<LessonDto>(lesson);

                // Load sub-lessons for each lesson
                var subLessons = await _unitOfWork.SubLessons.FindAsync(sl => sl.LessonId == lesson.LessonId && !sl.IsDeleted);
                lessonDto.SubLessons = subLessons
                    .OrderBy(sl => sl.OrderIndex)
                    .Select(sl => _mapper.Map<SubLessonDto>(sl))
                    .ToList();
                lessonDto.TotalDuration = subLessons.Sum(sl => sl.Duration);
                lessonDto.TotalSubLessons = lessonDto.SubLessons.Count;
                lessonDto.CompletedSubLessons = 0;
                lessonDto.ProgressPct = 0;
                lessonDto.ProgressStatus = "NotStarted";

                lessonDtos.Add(lessonDto);
            }

            return lessonDtos;
        }

        // hàm tạo ra lesson mới
        public async Task<LessonDto> CreateLessonAsync(CreateLessonDto dto)
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(dto.Title))
                throw new InvalidOperationException("Tiêu đề bài học không được để trống");

            if (dto.CreatedBy == null)
                throw new InvalidOperationException("Thiếu thông tin người tạo");

            // Check if course exists
            var course = await _unitOfWork.Courses.GetByIdAsync(dto.CourseId);
            if (course == null || course.IsDeleted)
                throw new InvalidOperationException("Khóa học không tồn tại");

            // Check if user exists
            var user = await _unitOfWork.Users.GetByIdAsync(dto.CreatedBy.Value);
            if (user == null || user.IsDeleted)
                throw new InvalidOperationException("Người tạo không tồn tại");

            // Tự động tính OrderIndex: lấy OrderIndex lớn nhất + 1
            var existingLessons = await _unitOfWork.Lessons.FindAsync(l => l.CourseId == dto.CourseId && !l.IsDeleted);
            var maxOrderIndex = existingLessons.Any() ? existingLessons.Max(l => l.OrderIndex) : -1;
            var nextOrderIndex = maxOrderIndex + 1;

            var lesson = new Lesson
            {
                CourseId = dto.CourseId,
                Title = dto.Title.Trim(),
                Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
                //ContentType = "Container", // Mặc định là Container vì lesson chỉ chứa sub-lessons
                OrderIndex = nextOrderIndex,
                CreatedAt = DateTime.UtcNow.AddHours(7),
                CreatedBy = dto.CreatedBy.Value
            };

            await _unitOfWork.Lessons.AddAsync(lesson);
            await _unitOfWork.SaveChangesAsync();

            return _mapper.Map<LessonDto>(lesson);
        }



        private async Task<CourseDto> MapToCourseDtoAsync(Course course, bool includeLessons = false, int? userId = null)
        {
            var dto = _mapper.Map<CourseDto>(course);

            // khởi tạo các trường, đảm bảo không null
            //01 Đảm bảo các list luôn được khởi tạo, không bao giờ null
            dto.Lessons = dto.Lessons ?? new List<LessonDto>();
            dto.Documents = dto.Documents ?? new List<DocumentDto>();
            // Đảm bảo Description không null
            dto.Description = dto.Description ?? string.Empty;


            //02 Lấy TargetLevel từ TargetLevelLookup nếu có, fallback về TargetLevel string
            if (course.TargetLevelLookup != null)
            {
                dto.TargetLevel = course.TargetLevelLookup.Name;
            }
            else if (string.IsNullOrWhiteSpace(dto.TargetLevel))
            {
                dto.TargetLevel = course.TargetLevel;
            }

            // Ensure creator info even if navigation chưa được include
            // 03 Lấy thông tin người tạo nếu chưa có
            if (string.IsNullOrWhiteSpace(dto.CreatedByName) || dto.LecturerImageUrl == null)
            {
                var createdByUser = await _unitOfWork.Users.GetByIdAsync(course.CreatedBy);
                dto.CreatedByName = createdByUser?.FullName ?? "Unknown";
                dto.LecturerImageUrl = createdByUser?.AvatarUrl;
            }



            // Check enrollment nếu có userId
            // 04 Kiểm tra user đã enroll khóa học này chưa
            //Lấy deadline nếu đã enroll
            // Tự động cập nhật status nếu quá deadline
            dto.IsEnrolled = false;
            dto.Deadline = null;
            if (userId.HasValue && userId.Value > 0)
            {
                // Kiểm tra deadline và tự động chuyển sang "Failed" nếu quá deadline
                await CheckAndUpdateDeadlineStatusAsync(userId.Value, course.CourseId);
                
                var enrollment = await _unitOfWork.Enrollments.FirstOrDefaultAsync(e =>
                    e.UserId == userId.Value && e.CourseId == course.CourseId && !e.IsDeleted);
                if (enrollment != null)
                {
                    dto.IsEnrolled = true;
                    dto.Deadline = enrollment.Deadline;
                }
            }




            // 05 Load lessons kèm tiến trình học nếu includeLessons = true
            //Load tất cả lessons và sub-lessons
            //Load progress của user(nếu có userId)
            //Tính progress cho từng lesson
            //Cập nhật LessonProgress trong database
            if (includeLessons)
            {
                // Nếu lessons đã được load sẵn (từ Include), sử dụng chúng
                var lessons = course.Lessons != null && course.Lessons.Any()// được dùng để lấy danh sách lesson trong course
                    ? course.Lessons.Where(l => !l.IsDeleted).OrderBy(l => l.OrderIndex).ToList()// nếu trong course đã có lesson thì lấy lesson đó
                    : (await _unitOfWork.Lessons.FindAsync(l => l.CourseId == course.CourseId && !l.IsDeleted))// nếu chưa có thì lấy từ db
                        .OrderBy(l => l.OrderIndex)
                        .ToList();

                // lay tien trinh hoc subleeson cho user
                var subLessonProgressLookup = new Dictionary<int, SubLessonProgress>();// tạo dictionary để lưu trữ tiến trình học sublesson theo khóa va value
                var lessonProgressLookup = new Dictionary<int, LessonProgress>();// tạo dictionary để lưu trữ tiến trình học lesson theo khóa va value, value ở đây chính là object lessontProgress
                LearningProgress? courseProgress = null;
                var progressChanged = false;

                if (userId.HasValue && userId.Value > 0)
                {
                    var subProgress = await _unitOfWork.SubLessonProgresses
                        .FindAsync(sp => sp.UserId == userId.Value && sp.CourseId == course.CourseId && !sp.IsDeleted);
                    subLessonProgressLookup = subProgress.ToDictionary(sp => sp.SubLessonId);// truyen sublessonId thanh int cua subLessonProgress và cái phần SublessonProgress đó chính là SubProgress

                    var lessonProgresses = await _unitOfWork.LessonProgresses
                        .FindAsync(lp => lp.UserId == userId.Value && lp.CourseId == course.CourseId && !lp.IsDeleted);
                    lessonProgressLookup = lessonProgresses.ToDictionary(lp => lp.LessonId); // cũng truyền lessonId thành int của lessonProgress và cái phần LessonProgress đó chính là lp

                    courseProgress = (await _unitOfWork.LearningProgresses
                        .FindAsync(cp => cp.UserId == userId.Value && cp.CourseId == course.CourseId && !cp.IsDeleted))
                        .FirstOrDefault();
                }

                var lessonDtos = new List<LessonDto>();//
                foreach (var lesson in lessons)//
                {//
                    var lessonDto = _mapper.Map<LessonDto>(lesson);///////Mapping lesson to lessonDto

                    // Đảm bảo Description không null
                    lessonDto.Description = lessonDto.Description ?? string.Empty;

                    // Load sub-lessons for each lesson
                    var subLessons = await _unitOfWork.SubLessons.FindAsync(sl => sl.LessonId == lesson.LessonId && !sl.IsDeleted);
                    lessonDto.SubLessons = subLessons
                        .OrderBy(sl => sl.OrderIndex)
                        .Select(sl =>
                        {
                            var subLessonDto = _mapper.Map<SubLessonDto>(sl);
                            // Đảm bảo Description không null
                            subLessonDto.Description = subLessonDto.Description ?? string.Empty;
                            return subLessonDto;
                        })
                        .ToList();


                    lessonDto.TotalDuration = subLessons.Sum(sl => sl.Duration);



                    if (userId.HasValue && userId.Value > 0)
                    {
                        foreach (var subLessonDto in lessonDto.SubLessons)
                        {
                            if (subLessonProgressLookup.TryGetValue(subLessonDto.Id, out var subProgress)) 
       //tìm kiếm trong dictionary subLessonProgressLookup với key là subLessonDto.Id nếu tìm thấy (out vả subProgress) thì gán giá trị cho subProgress
                            {
                                subLessonDto.IsCompleted = subProgress.IsCompleted;
                                subLessonDto.CompletedAt = subProgress.CompletedAt;
                            }
                        }
                    }

                    lessonDto.TotalSubLessons = lessonDto.SubLessons.Count;
                    var calculatedCompletedSubLessons = lessonDto.SubLessons.Count(sl => sl.IsCompleted);
                    lessonDto.CompletedSubLessons = calculatedCompletedSubLessons;
                    lessonDto.ProgressPct = lessonDto.TotalSubLessons == 0 // == 0 được dùng để tránh cho cái Total Sublesson = 0 nếu khác 0 thì sẽ tính phần trăm
                        ? 0
                        : Math.Round((decimal)calculatedCompletedSubLessons / lessonDto.TotalSubLessons * 100, 2); // đây là tính chia phần trăm,
                                                                                                                   // được tính bằng công thức: số sublesson đã hoàn thành chia cho tổng số sublesson nhân với 100 và làm tròn đến 2 chữ số thập phân
                    lessonDto.ProgressStatus = ResolveProgressStatus(lessonDto.ProgressPct);
                    //sử dụng hàm ResolveProgressStatus để xác định trạng thái tiến trình dựa trên phần trăm tiến trình

                    if (userId.HasValue && userId.Value > 0)
                    {
                        //lessonProgressLookup là Dictionary<int, LessonProgress>
                        //                                   id của lesson,  object lessonProgress
                        if (lessonProgressLookup.TryGetValue(lesson.LessonId, out var existingLessonProgress)) // gọi ra cai lessonProgressLookup để tìm kiếm LessonId hiện tại nếu tìm thấy thì gán vào existingLessonProgress
                        {
                            existingLessonProgress.TotalSubLessons = lessonDto.TotalSubLessons;
                            existingLessonProgress.CompletedSubLessons = lessonDto.CompletedSubLessons;
                            existingLessonProgress.ProgressPct = lessonDto.ProgressPct;
                            existingLessonProgress.Status = lessonDto.ProgressStatus;
                            existingLessonProgress.LastAccessedAt = DateTime.UtcNow.AddHours(7);
                            existingLessonProgress.UpdatedAt = DateTime.UtcNow;
                            await _unitOfWork.LessonProgresses.UpdateAsync(existingLessonProgress);
                        }
                        else
                        {
                            var newLessonProgress = new LessonProgress
                            {
                                UserId = userId.Value,
                                LessonId = lesson.LessonId,
                                CourseId = course.CourseId,
                                TotalSubLessons = lessonDto.TotalSubLessons,
                                CompletedSubLessons = lessonDto.CompletedSubLessons,
                                ProgressPct = lessonDto.ProgressPct,
                                Status = lessonDto.ProgressStatus,
                                LastAccessedAt = DateTime.UtcNow.AddHours(7),
                                CreatedAt = DateTime.UtcNow.AddHours(7),
                                UpdatedAt = DateTime.UtcNow.AddHours(7)
                            };
                            await _unitOfWork.LessonProgresses.AddAsync(newLessonProgress);
                            lessonProgressLookup[lesson.LessonId] = newLessonProgress;
                        }

                        progressChanged = true;
                    }

                    lessonDtos.Add(lessonDto);
                }

                dto.Lessons = lessonDtos; // gán toàn bộ danh sách của lesson vừa tạo vào trong dto.Lessons
                dto.TotalLessons = lessonDtos.Count;// đếm tổng số lesson trong danh sách lessonDtos và gán vào dto.TotalLessons
                dto.CompletedLessons = lessonDtos.Count(l => l.ProgressPct >= 100); // chỉ lấy ra các lesson có tiến trình hoàn thành 100%

                if (userId.HasValue && userId.Value > 0)
                {
                    if (dto.TotalLessons > 0)
                    {

                        //06 Tính Progress của Course
                        dto.ProgressPct = Math.Round(lessonDtos.Sum(l => l.ProgressPct) / dto.TotalLessons, 2);
                        //vi du có 3 courses với tiến trình lần lượt là 100%, 50%, 0% , thì sẽ là 150 / 3 = 50%
                        // tính phần trăm tiến trình tổng thể của course bằng cách lấy tổng phần trăm tiến trình của tất cả các lesson chia cho tổng số lesson
                        dto.ProgressStatus = ResolveProgressStatus(dto.ProgressPct);
                    }
                    else
                    {
                        dto.ProgressPct = 0;
                        dto.ProgressStatus = "NotStarted";
                    }

                    if (courseProgress != null)
                    {
                        // Kiểm tra xem có failed do deadline không
                        var enrollmentCheck = await _unitOfWork.Enrollments
                            .FirstOrDefaultAsync(e => e.UserId == userId.Value && e.CourseId == course.CourseId && !e.IsDeleted);
                        
                        var isFailedByDeadline = false;
                        if (enrollmentCheck != null && enrollmentCheck.Status == "Failed")
                        {
                            var now = DateTime.UtcNow.AddHours(7);
                            if (enrollmentCheck.Deadline.HasValue && now > enrollmentCheck.Deadline.Value)
                            {
                                isFailedByDeadline = true;
                            }
                        }
                        
                        // Cập nhật progress (cho phép học tiếp)
                        courseProgress.ProgressPct = dto.ProgressPct;
                        
                        // Logic : 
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
                            courseProgress.Status = dto.ProgressPct >= 100 ? "InProgress" : dto.ProgressStatus;
                        }
                        
                        courseProgress.LastAccessedAt = DateTime.UtcNow.AddHours(7);
                        courseProgress.UpdatedAt = DateTime.UtcNow.AddHours(7);
                        await _unitOfWork.LearningProgresses.UpdateAsync(courseProgress);
                    }
                    else
                    {
                        courseProgress = new LearningProgress
                        {
                            UserId = userId.Value,
                            CourseId = course.CourseId,
                            ProgressPct = dto.ProgressPct,
                            Status = dto.ProgressStatus,
                            LastAccessedAt = DateTime.UtcNow.AddHours(7),
                            CreatedAt = DateTime.UtcNow.AddHours(7),
                            UpdatedAt = DateTime.UtcNow.AddHours(7)
                        };
                        await _unitOfWork.LearningProgresses.AddAsync(courseProgress);
                    }

                    // Kiểm tra deadline và tự động chuyển sang "Failed" nếu quá deadline
                    await CheckAndUpdateDeadlineStatusAsync(userId.Value, course.CourseId);
                    
                    // Đồng bộ Enrollment.ProgressPct và Status từ LearningProgress
                    var enrollment = await _unitOfWork.Enrollments
                        .FirstOrDefaultAsync(e => e.UserId == userId.Value && e.CourseId == course.CourseId && !e.IsDeleted);
                    if (enrollment != null)
                    {
                        enrollment.ProgressPct = courseProgress.ProgressPct;
                        
                        // Kiểm tra xem có failed do deadline không
                        var now = DateTime.UtcNow.AddHours(7);
                        var isFailedByDeadline = enrollment.Status == "Failed" && 
                                                 enrollment.Deadline.HasValue && 
                                                 now > enrollment.Deadline.Value;
                        
                        // Đồng bộ status từ LearningProgress
                        // Nếu failed do deadline: luôn giữ "Failed" (cả Enrollment và LearningProgress)
                        // Nếu không phải failed do deadline: đồng bộ status từ LearningProgress
                        if (isFailedByDeadline)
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
                        enrollment.UpdatedAt = now;
                        await _unitOfWork.Enrollments.UpdateAsync(enrollment);
                    }

                    progressChanged = true;
                }

                if (progressChanged)
                {
                    await _unitOfWork.SaveChangesAsync();
                }

                //07 Load documents
                var documents = await _unitOfWork.Documents.FindAsync(d => d.CourseId == course.CourseId && !d.IsDeleted);
                var documentDtos = new List<DocumentDto>();
                foreach (var document in documents.OrderByDescending(d => d.CreatedAt))
                {
                    var documentDto = await MapToDocumentDtoAsync(document);
                    documentDtos.Add(documentDto);
                }
                dto.Documents = documentDtos;

                //08 Load quiz (lấy quiz mới nhất nếu có nhiều quiz)
                var quizzes = await _unitOfWork.Quizzes.FindAsync(q => q.CourseId == course.CourseId && !q.IsDeleted);
                var latestQuiz = quizzes.OrderByDescending(q => q.CreatedAt).FirstOrDefault();
                if (latestQuiz != null)
                {
                    dto.Quiz = await MapToQuizDtoAsync(latestQuiz, userId);
                    dto.QuizId = latestQuiz.QuizId;
                }
                else
                {
                    dto.Quiz = null;
                    dto.QuizId = null;
                }
            }
            else
            {
                // Khi không includeLessons, vẫn đảm bảo các giá trị được khởi tạo
                dto.Lessons = new List<LessonDto>();
                dto.Documents = new List<DocumentDto>();
                dto.Quiz = null;
                dto.QuizId = null;
                dto.TotalLessons = 0;
                dto.CompletedLessons = 0;
                dto.Description = dto.Description ?? string.Empty;
            }

            return dto;
        }

        private async Task<CourseForManagementDto> MapToCourseForManagementDtoAsync(Course course)
        {
            // Load creator info
            var createdByUser = await _unitOfWork.Users.GetByIdAsync(course.CreatedBy);
            
            var dto = new CourseForManagementDto
            {
                CourseId = course.CourseId,
                Name = course.Name,
                Description = course.Description ?? string.Empty,
                Status = course.Status,
                CourseType = course.CourseType,
                CourseTypeId = course.CourseTypeId,
                // Lấy TargetLevel từ TargetLevelLookup nếu có, fallback về TargetLevel string
                TargetLevel = course.TargetLevelLookup != null ? course.TargetLevelLookup.Name : course.TargetLevel,
                TargetLevelId = course.TargetLevelId,
                Duration = course.Duration,
                CreatedBy = course.CreatedBy,
                CreatedByName = createdByUser?.FullName ?? "Unknown",
                CreatedAt = course.CreatedAt
            };

            return dto;
        }

        private async Task<DocumentDto> MapToDocumentDtoAsync(Document document)
        {
            var course = await _unitOfWork.Courses.GetByIdAsync(document.CourseId);
            var creator = await _unitOfWork.Users.GetByIdAsync(document.CreatedBy);

            return new DocumentDto
            {
                DocumentId = document.DocumentId,
                CourseId = document.CourseId,
                CourseName = course?.Name ?? string.Empty,
                FileName = document.FileName,
                FileType = document.FileType,
                FileSize = document.FileSize,
                FileSizeFormatted = FormatFileSize(document.FileSize),
                FileUrl = document.FileUrl,
                PublicId = document.PublicId,
                CreatedBy = document.CreatedBy,
                CreatedByName = creator?.FullName ?? string.Empty,
                CreatedAt = document.CreatedAt,
                UpdatedAt = document.UpdatedAt
            };
        }

        private async Task<QuizDto> MapToQuizDtoAsync(Quiz quiz, int? userId = null)
        {
            // Load related data
            var course = await _unitOfWork.Courses.GetByIdAsync(quiz.CourseId);
            var questions = await _unitOfWork.Questions.FindAsync(q => q.QuizId == quiz.QuizId && !q.IsDeleted);

            var questionDtos = new List<QuestionDto>();
            foreach (var question in questions.OrderBy(q => q.OrderIndex))
            {
                var options = await _unitOfWork.AnswerOptions.FindAsync(a => a.QuestionId == question.QuestionId);
                question.AnswerOptions = options.ToList();

                var questionDto = _mapper.Map<QuestionDto>(question);
                questionDtos.Add(questionDto);
            }

            // Load user's quiz attempt status (nếu có userId)
            bool isCompleted = false;
            decimal? userScore = null;
            int userAttemptCount = 0;
            int remainingAttempts = quiz.AttemptLimit; // Mặc định = AttemptLimit nếu chưa làm

            if (userId.HasValue && userId.Value > 0)
            {
                // Lấy TẤT CẢ attempts đã submit của user
                var userAttempts = await _unitOfWork.QuizAttempts.FindAsync(qa =>
                    qa.QuizId == quiz.QuizId &&
                    qa.UserId == userId.Value &&
                    qa.SubmittedAt != null); // Chỉ lấy attempts đã submit

                userAttemptCount = userAttempts.Count();
                remainingAttempts = Math.Max(0, quiz.AttemptLimit - userAttemptCount);

                // Lấy attempt MỚI NHẤT để lấy score
                var latestAttempt = userAttempts
                    .OrderByDescending(qa => qa.SubmittedAt)
                    .FirstOrDefault();

                if (latestAttempt != null)
                {
                    isCompleted = true;
                    userScore = latestAttempt.Score; // Score đã là percentage (0-100)
                }
            }

            return new QuizDto
            {
                QuizId = quiz.QuizId,
                CourseId = quiz.CourseId,
                CourseName = course?.Name ?? string.Empty,
                Title = quiz.Title,
                PassScore = quiz.PassScore,
                AttemptLimit = quiz.AttemptLimit,
                TimeLimit = quiz.TimeLimit,
                CreatedAt = quiz.CreatedAt,
                UpdatedAt = quiz.UpdatedAt,
                Questions = questionDtos,
                IsCompleted = isCompleted,
                UserScore = userScore,
                UserAttemptCount = userAttemptCount,
                RemainingAttempts = remainingAttempts
            };
        }

        private static string ResolveProgressStatus(decimal pct)
        {
            if (pct >= 100) return "Completed";
            if (pct > 0) return "InProgress";
            return "NotStarted";
        }

        /// <summary>
        /// Kiểm tra deadline và tự động chuyển sang "Failed" nếu quá deadline mà chưa học xong, Chỉ dành cho deadline của Enrollment
        /// </summary>
        private async Task CheckAndUpdateDeadlineStatusAsync(int userId, int courseId)
        {
            var enrollment = await _unitOfWork.Enrollments
                .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId && !e.IsDeleted);// tìm kiếm các enrollment của user và course thông qua userid va courseid

            if (enrollment == null) return;

            // Chỉ check nếu có deadline và deadline đã qua
            if (!enrollment.Deadline.HasValue) return; // kiểm tra xem có deadline không

            var now = DateTime.UtcNow.AddHours(7);
            if (now <= enrollment.Deadline.Value) return; //Kiểm tra xem now có > deadline hay không?, Chỉ tiếp tục khi now > enrollment.Deadline.Value (đã quá deadline)
            //kiểm tra nếu chưa quá deadline thì dừng; chỉ tiếp tục khi đã quá deadline.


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

        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }

        private async Task<(int? courseTypeId, string? courseTypeName)> ResolveCourseTypeAsync(int? courseTypeId)
        {
            if (!courseTypeId.HasValue || courseTypeId.Value <= 0)
            {
                return (null, null);
            }

            var courseType = await _unitOfWork.CourseTypeLookups.GetByIdAsync(courseTypeId.Value);
            if (courseType == null || courseType.IsDeleted)
            {
                throw new InvalidOperationException("CourseTypeId không hợp lệ");
            }
            if (!courseType.IsActive)
            {
                throw new InvalidOperationException("CourseType đã bị vô hiệu hóa");
            }

            return (courseType.CourseTypeId, courseType.Name);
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

        public async Task<PagedResult<LecturerCourseDto>> GetLecturerCoursesAsync(int lecturerId, int pageNumber = 1, int pageSize = 10, string? searchTerm = null)
        {
            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1) pageSize = 10;

            // kiểm tra xem lecturer có tồn tại không = cách truyền lecturerId vào để tìm kiếm
            var lecturer = await _unitOfWork.Users.GetByIdAsync(lecturerId);
            if (lecturer == null || lecturer.IsDeleted)
                throw new InvalidOperationException("Lecturer không tồn tại");


            // Lấy danh sách khóa học của lecturer( createdBy = lecturerId)
            // sắp xếp theo ngày update giảm dần
            var query = _unitOfWork.Courses
                .GetQueryable()
                .Where(c => c.CreatedBy == lecturerId && !c.IsDeleted);

            // Filter by keyword (search in course name, description, status, course type)
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var keyword = searchTerm.Trim().ToLowerInvariant();
                query = query.Where(c =>
                    (c.Name ?? "").ToLower().Contains(keyword) ||
                    (c.Description ?? "").ToLower().Contains(keyword) ||
                    (c.Status ?? "").ToLower().Contains(keyword) ||
                    (c.CourseType ?? "").ToLower().Contains(keyword));
            }

            query = query.OrderByDescending(c => c.UpdatedAt);

            // Đếm tổng số khóa học, sử dụng count async để đếm
            var totalCourses = await query.CountAsync();

            // Phân trang
            var courses = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();



            // tạo biến courseIds để lấy tất cả courseId trong danh sách courses
            var courseIds = courses.Select(c => c.CourseId).ToList();
            // Lấy tất cả lessons thuộc các courseId trên
            var lessons = await _unitOfWork.Lessons
                .GetQueryable()
                .Where(l => courseIds.Contains(l.CourseId) && !l.IsDeleted)
                //lấy ra đúng 2 trường lessonid và courseid
                .Select(l => new { l.LessonId, l.CourseId })
                .ToListAsync();

            // Tạo danh sách lessonIds từ lessons để dùng trong truy vấn sub-lessons
            var lessonIds = lessons.Select(l => l.LessonId).ToList();

            // tạo dictionary để map lessonId với courseId
            // dictionary có dạng key là lessonId, value là courseId
            var lessonToCourse = lessons.ToDictionary(l => l.LessonId, l => l.CourseId);

            // Lấy tất cả sub-lessons thuộc các lessonIds trên
            var subLessons = await _unitOfWork.SubLessons
                .GetQueryable()
                .Where(sl => lessonIds.Contains(sl.LessonId) && !sl.IsDeleted)
                .Select(sl => new { sl.LessonId, sl.Duration })
                .ToListAsync();

            // Tính tổng duration của sub-lessons theo courseId
            var durationByCourse = subLessons
            // sử dụng groupby để nhóm các sub-lessons theo courseId
                .GroupBy(sl => lessonToCourse.ContainsKey(sl.LessonId) ? lessonToCourse[sl.LessonId] : 0)
                // lọc bỏ các nhóm không hợp lệ (không có courseId)
                .Where(g => g.Key != 0)
                // tạo dictionary với key là courseId, value là tổng duration của sub-lessons trong course đó
                .ToDictionary(g => g.Key, g => g.Sum(sl => sl.Duration));

            // Map sang LecturerCourseDto
            var result = courses
                // sữ dụng Select để chuyển đổi từng course thành LecturerCourseDto
                .Select(c =>
                {
                    // Lấy tổng duration từ dictionary mà vừa tính ở phía trên, nếu không có thì là 0
                    var totalDurationMinutes = durationByCourse.TryGetValue(c.CourseId, out var totalMinutes)
                        ? totalMinutes
                        : 0;

                    // Ưu tiên duration do lecturer nhập khi tạo course (trường Duration của Course),
                    // fallback sang tổng duration của sub-lessons nếu chưa thiết lập.
                    var finalDuration = c.Duration ?? totalDurationMinutes;

                    // Trả về LecturerCourseDto
                    return new LecturerCourseDto
                    {
                        CourseId = c.CourseId,
                        CourseName = c.Name,
                        CourseType = c.CourseType,
                        Duration = finalDuration,
                        Level = c.TargetLevel, // Lấy từ user.Level
                        Status = c.Status,
                        RejectionReason = c.RejectionReason
                    };
                });

            return new PagedResult<LecturerCourseDto>
            {
                Total = totalCourses,
                Items = result,
                Page = pageNumber,
                PageSize = pageSize
            };
        }
        public async Task<IEnumerable<UserCourseViewDto>> GetUserCoursesViewAsync(int? userId = null)
        {
            // Lấy enrollments nếu có userId để check course "Rejected" và lấy deadline
            HashSet<int> enrolledCourseIds = new HashSet<int>(); //sử dụng hashset để lưu trữ courseId của các khóa học mà user đã đăng ký
                                                                 //( chỉ trả ra true hoặc false thôi)

            // được sử dụng để Lấy deadline của enrollment
            Dictionary<int, DateTime?> enrollmentDeadlines = new Dictionary<int, DateTime?>();

            if (userId.HasValue && userId.Value > 0)
            {
                // tìm kiếm các enrollment của user thông qua userId
                var enrollments = await _unitOfWork.Enrollments
                    .GetQueryable()
                    .Where(e => e.UserId == userId.Value && !e.IsDeleted)
                    .ToListAsync();
                //đưa các courseId vào trong HashSet để dễ dàng kiểm tra xem user đã đăng ký khóa học nào
                enrolledCourseIds = enrollments.Select(e => e.CourseId).ToHashSet();
                //lấy deadline của từng enrollment và lưu vào dictionary với key là courseId và value là deadline
                enrollmentDeadlines = enrollments.ToDictionary(e => e.CourseId, e => e.Deadline);
            }
            
            // Logic hiển thị course:
            // - Course "Approved" → hiển thị cho tất cả
            // - Course "Rejected" → chỉ hiển thị cho người đã enroll (để họ làm nốt)
            // - Course "Rejected" → ẩn với người chưa enroll
            var courses = await _unitOfWork.Courses
                .GetQueryable()
                .Where(c => !c.IsDeleted && 
                    (c.Status == CourseStatuses.Approved || 
                     (c.Status == CourseStatuses.Rejected && enrolledCourseIds.Contains(c.CourseId))))
                .ToListAsync();

            // Lấy tất cả lessons không bị xóa
            var allLessons = await _unitOfWork.Lessons
                .GetQueryable()
                .Where(l => !l.IsDeleted)
                .ToListAsync();

            // Lấy tất cả sublessons không bị xóa
            var allSubLessons = await _unitOfWork.SubLessons
                .GetQueryable()
                .Where(sl => !sl.IsDeleted)
                .ToListAsync();

            // Lấy tất cả creators một lần để tránh N+1 query
            var creatorIds = courses.Select(c => c.CreatedBy).Distinct().ToList();
            var allCreators = await _unitOfWork.Users
                .GetQueryable()
                .Where(u => creatorIds.Contains(u.UserId) && !u.IsDeleted)
                .ToListAsync();
            var creatorsDict = allCreators.ToDictionary(u => u.UserId, u => u);

            // Tạo dictionary để lookup nhanh
            var lessonsByCourse = allLessons
                .GroupBy(l => l.CourseId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var subLessonsByLesson = allSubLessons
                .GroupBy(sl => sl.LessonId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var result = new List<UserCourseViewDto>();

            foreach (var course in courses)
            {
                // Lấy creator từ dictionary
                var creator = creatorsDict.ContainsKey(course.CreatedBy)
                    ? creatorsDict[course.CreatedBy]
                    : null;
                var creatorName = creator?.FullName ?? "Unknown";
                var level = creator?.Level;

                // Lấy lessons trong course
                var lessons = lessonsByCourse.ContainsKey(course.CourseId)
                    ? lessonsByCourse[course.CourseId]
                    : new List<Lesson>();

                // Chỉ tính sub-lessons thực sự tồn tại (không tính lessons rỗng)
                var subLessonsForCourse = new List<SubLesson>();
                foreach (var lesson in lessons)
                {
                    if (subLessonsByLesson.ContainsKey(lesson.LessonId))
                    {
                        subLessonsForCourse.AddRange(subLessonsByLesson[lesson.LessonId]);
                    }
                }

                var totalSubLessons = subLessonsForCourse.Count;
                var totalDuration = subLessonsForCourse.Sum(sl => sl.Duration);

                var isEnrolled = enrolledCourseIds.Contains(course.CourseId);
                var deadline = isEnrolled && enrollmentDeadlines.ContainsKey(course.CourseId)
                    ? enrollmentDeadlines[course.CourseId]
                    : null;

                result.Add(new UserCourseViewDto
                {
                    CourseId = course.CourseId,
                    CourseName = course.Name,
                    Level = level,
                    TotalLesson = totalSubLessons,
                    TotalDuration = totalDuration,
                    CreatorName = creatorName,
                    ImageUrl = course.ImageUrl,
                    IsEnrolled = isEnrolled,
                    Deadline = deadline
                });
            }

            return result;
        }
        // Được dùng để submit course,chuyển trạng thái từ Draft hoặc rejected lên Pending
        public async Task<CourseDto?> SubmitCourseAsync(int courseId, int lecturerId)
        {
            // truyền vào courseId để kiểm tra xem course đó thực sự là course nào?
            var course = await _unitOfWork.Courses.GetByIdAsync(courseId);
            if (course == null || course.IsDeleted)
            {
                return null;
            }

            // validation: Chỉ được submit course do chính mình tạo
            if (course.CreatedBy != lecturerId)
            {
                throw new InvalidOperationException("You can not submit other person course");
            }

            //chỉ cho phép submit từ Draft hoặc Rejected
            if (!course.Status.Equals(CourseStatuses.Draft, StringComparison.OrdinalIgnoreCase) && 
                !course.Status.Equals(CourseStatuses.Rejected, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("can only submit course if status is Draft or Rejected");
            }

            // Validation: Course phải có ít nhất 1 lesson
            var lessons = await _unitOfWork.Lessons.FindAsync(l => l.CourseId == courseId && !l.IsDeleted);
            if (!lessons.Any())
            {
                throw new InvalidOperationException("Course must have atlease 1 Lesson inside");
            }

            //// Validation: Mỗi lesson phải có ít nhất 1 sublesson
            foreach (var lesson in lessons)
            {
                var subLessons = await _unitOfWork.SubLessons.FindAsync(sl => sl.LessonId == lesson.LessonId && !sl.IsDeleted);
                if (!subLessons.Any())
                {
                    throw new InvalidOperationException($"Lesson '{lesson.Title}' Must have atleast 1 sublesson to Submit");
                }
            }

            //// Validation: Course phải có ít nhất 1 document
            var documents = await _unitOfWork.Documents.FindAsync(d => d.CourseId == courseId && !d.IsDeleted);
            if (!documents.Any())
            {
                throw new InvalidOperationException("Course Must have Atleast 1 Document to submit");
            }

            // Validation: Course phải có ít nhất 1 câu hỏi (question trong quiz)
            var quizzes = await _unitOfWork.Quizzes.FindAsync(q => q.CourseId == courseId && !q.IsDeleted);
            var totalQuestions = 0;
            foreach (var quiz in quizzes)
            {
                var questions = await _unitOfWork.Questions.FindAsync(q => q.QuizId == quiz.QuizId && !q.IsDeleted);
                totalQuestions += questions.Count();
            }
            if (totalQuestions == 0)
            {
                throw new InvalidOperationException("Course phải có ít nhất 1 câu hỏi (question) trong quiz để có thể submit");
            }

            // chuyển trạng thai course sang Pending
            course.Status = CourseStatuses.Pending;
            course.UpdatedAt = DateTime.UtcNow.AddHours(7);

            await _unitOfWork.Courses.UpdateAsync(course);
            await _unitOfWork.SaveChangesAsync();

            return await MapToCourseDtoAsync(course);
        }

        //public async Task<IEnumerable<LecturerCourseApproved>> GetApprovedCoursesByLecturerAsync(int lecturerId)
        //{
        //    var allCourses = await _unitOfWork.Courses.GetAllAsync();
        //    var courses = allCourses
        //        .Where(c => !c.IsDeleted && 
        //                   c.CreatedBy == lecturerId && 
        //                   c.Status == CourseStatuses.Approved)
        //        .OrderByDescending(c => c.UpdatedAt)
        //        .ToList();

        //    var result = new List<LecturerCourseApproved>();
        //    foreach (var course in courses)
        //    {
        //        result.Add(await MapToCourseDtoAsync(course, includeLessons: true));
        //    }
        //    return result;
        //}
        public async Task<IEnumerable<EmployeeCourseEnrolled>> EmployeeCourseEnrolledForManagerAsync(int employeeId)
        {
            // Lấy tất cả các enrollments của employee (courses mà employee đã enroll vào)
            // Không filter theo Status để lấy tất cả courses đã enroll (kể cả nếu course bị reject sau khi enroll)
            var enrollments = await _unitOfWork.Enrollments
                .GetQueryable()
                .Include(e => e.Course)
                .Where(e => e.UserId == employeeId && 
                           !e.IsDeleted && 
                           !e.Course.IsDeleted)
                .OrderByDescending(e => e.StartedAt ?? e.CreatedAt)
                .ToListAsync();

            if (enrollments == null || !enrollments.Any())
                return new List<EmployeeCourseEnrolled>();

            var result = new List<EmployeeCourseEnrolled>();

            // Lấy tất cả LearningProgress của employee để tránh query nhiều lần trong loop
            var courseIds = enrollments.Select(e => e.CourseId).Distinct().ToList();
            var allLearningProgresses = await _unitOfWork.LearningProgresses
                .FindAsync(lp => lp.UserId == employeeId && 
                               !lp.IsDeleted && 
                               courseIds.Contains(lp.CourseId));
            var progressLookup = allLearningProgresses.ToDictionary(lp => lp.CourseId, lp => lp);

            foreach (var enrollmentItem in enrollments)
            {
                var course = enrollmentItem.Course;
                if (course == null) continue;

                // Kiểm tra deadline và tự động chuyển sang "Failed" nếu quá deadline
                await CheckAndUpdateDeadlineStatusAsync(employeeId, course.CourseId);
                
                // Reload enrollment sau khi có thể đã được update
                var enrollment = await _unitOfWork.Enrollments
                    .FirstOrDefaultAsync(e => e.EnrollmentId == enrollmentItem.EnrollmentId && !e.IsDeleted);
                if (enrollment == null) continue;

                // Reload progress sau khi có thể đã được update
                var updatedProgress = await _unitOfWork.LearningProgresses
                    .FirstOrDefaultAsync(lp => lp.UserId == employeeId && lp.CourseId == course.CourseId && !lp.IsDeleted);

                // Lấy progress từ LearningProgress nếu có (chính xác hơn enrollment.ProgressPct)
                decimal progressPct = 0;
                if (updatedProgress != null)
                {
                    progressPct = updatedProgress.ProgressPct;
                }
                else
                {
                    // Fallback về enrollment.ProgressPct nếu không có LearningProgress
                    progressPct = enrollment.ProgressPct;
                }

                // Chỉ thêm vào result những courses có tiến trình học > 0 (đã bắt đầu học)
                if (progressPct >= 0)
                {
                    var dto = new EmployeeCourseEnrolled
                    {
                        CourseId = course.CourseId,
                        CourseName = course.Name,
                        StartDate = enrollment.StartedAt,
                        Deadline = enrollment.Deadline,
                        ProgressPct = progressPct
                    };

                    result.Add(dto);
                }
            }

            return result;
        }


        public async Task<IEnumerable<LecturerCourseApproved>> GetApprovedCoursesByLecturerAsync(int lecturerId)
        {
            var allCourses = await _unitOfWork.Courses.GetAllAsync();

            var courses = allCourses
                .Where(c => !c.IsDeleted &&
                            c.CreatedBy == lecturerId &&
                            c.Status == CourseStatuses.Approved)
                .OrderByDescending(c => c.UpdatedAt)
                .ToList();

            var result = new List<LecturerCourseApproved>();

            foreach (var course in courses)
            {
                var dto = new LecturerCourseApproved
                {
                    CourseId = course.CourseId,
                    CourseName = course.Name,
                    CreatedAt = course.CreatedAt
                };

                result.Add(dto);
            }

            return result;
        }


    }
}
