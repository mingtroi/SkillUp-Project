using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.DTOs;
using SkillUp.Application.Services;
using SkillUp.Application.Interfaces;
using SkillUp.Domain.Constants;
using Microsoft.EntityFrameworkCore;

namespace SkillUp.Api.Controllers
{
    /// <summary>
    /// Course Management
    /// APIs for managing courses and lessons
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Tags("Course Management")]
    public class CourseController : ControllerBase
    {
        private readonly ICourseService _courseService;
        private readonly ICloudinaryService _cloudinaryService;
        private readonly ILogger<CourseController> _logger;
        private readonly IUnitOfWork _uow;
        private readonly IFeedbackService _feedbackService;

        public CourseController(ICourseService courseService, ICloudinaryService cloudinaryService, ILogger<CourseController> logger, IUnitOfWork uow, IFeedbackService feedbackService)
        {
            _courseService = courseService;
            _cloudinaryService = cloudinaryService;
            _logger = logger;
            _uow = uow;
            _feedbackService = feedbackService;
        }

        /// <summary>
        /// Get paginated courses with filters (Manager view - limited fields)
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Admin,Manager")]
        [ProducesResponseType(typeof(PagedResult<CourseForManagementDto>), 200)]
        public async Task<ActionResult<PagedResult<CourseForManagementDto>>> GetCoursesForManager(
            [FromQuery] string? q,
            [FromQuery] string? search, // New search parameter (prioritized over q)
            [FromQuery] int? creatorId,
            [FromQuery] int? maxLevelId, // Filter: chỉ lấy courses có TargetLevelId <= maxLevelId
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            if (page <= 0) page = 1;
            if (pageSize <= 0) pageSize = 20;

            try
            {
                // Get all courses for manager (limited fields)
                var allCourses = await _courseService.GetAllCoursesForManagerAsync();

                // Filtering
                IEnumerable<CourseForManagementDto> filtered = allCourses;

                // Filter by keyword (prioritize search over q)
                var searchTerm = !string.IsNullOrWhiteSpace(search) ? search : q;
                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    var keyword = searchTerm.Trim().ToLower();
                    filtered = filtered.Where(c =>
                        (c.Name ?? "").ToLower().Contains(keyword) ||
                        (c.Description ?? "").ToLower().Contains(keyword) ||
                        (c.CreatedByName ?? "").ToLower().Contains(keyword)
                    );
                }

                if (creatorId.HasValue)
                {
                    filtered = filtered.Where(c => c.CreatedBy == creatorId.Value);
                }

                // Filter by maxLevelId: chỉ hiển thị courses có TargetLevelId <= maxLevelId
                // Dùng cho Learning Path: khi chọn level, chỉ hiển thị courses phù hợp
                if (maxLevelId.HasValue)
                {
                    filtered = filtered.Where(c => !c.TargetLevelId.HasValue || c.TargetLevelId.Value <= maxLevelId.Value);
                }

                // Count pending courses (before filtering)
                var pendingCount = await _uow.Courses
                    .GetQueryable()
                    .CountAsync(c => !c.IsDeleted && c.Status == CourseStatuses.Pending);

                // Paging
                var total = filtered.Count();
                var items = filtered
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                return Ok(new
                {
                    Total = total,
                    Items = items,
                    Page = page,
                    PageSize = pageSize,
                    PendingCount = pendingCount
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting paginated courses for manager");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get paginated courses with filters (Full course details)
        /// </summary>
        [HttpGet("manager")]
        [Authorize(Roles = "Admin,Manager")]
        [ProducesResponseType(typeof(PagedResult<CourseDto>), 200)]
        public async Task<ActionResult<PagedResult<CourseDto>>> GetCourses(
            [FromQuery] string? q,
            [FromQuery] string? search, // New search parameter (prioritized over q)
            [FromQuery] int? creatorId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            if (page <= 0) page = 1;
            if (pageSize <= 0) pageSize = 20;

            try
            {
                // Get all courses with full details
                var allCourses = await _courseService.GetAllCoursesAsync();

                // Filtering
                var filtered = allCourses.AsEnumerable();

                // Filter by keyword (prioritize search over q)
                var searchTerm = !string.IsNullOrWhiteSpace(search) ? search : q;
                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    var keyword = searchTerm.Trim().ToLower();
                    filtered = filtered.Where(c =>
                        (c.Name ?? "").ToLower().Contains(keyword) ||
                        (c.Description ?? "").ToLower().Contains(keyword) ||
                        (c.CreatedByName ?? "").ToLower().Contains(keyword)
                    );
                }

                if (creatorId.HasValue)
                {
                    filtered = filtered.Where(c => c.CreatedBy == creatorId.Value);
                }

                // Paging
                var total = filtered.Count();
                var items = filtered
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                return Ok(new PagedResult<CourseDto>
                {
                    Total = total,
                    Items = items,
                    Page = page,
                    PageSize = pageSize
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting paginated courses");
                return StatusCode(500, "Internal server error");
            }
        }
        /// <summary>
        /// Get paginated courses with filters
        /// </summary>
        //[HttpGet("Admin/Course")]
        //[Authorize(Roles = "Admin,Manager")]
        //[ProducesResponseType(typeof(PagedResult<CourseForManagementDto>), 200)]
        //public async Task<ActionResult<PagedResult<CourseForManagementDto>>> GetCoursesAdmin(
        //    [FromQuery] string? q,
        //    [FromQuery] int? creatorId,
        //    [FromQuery] int page = 1,
        //    [FromQuery] int pageSize = 20)
        //{
        //    if (page <= 0) page = 1;
        //    if (pageSize <= 0) pageSize = 20;

        //    try
        //    {
        //        // Get all courses for manager (limited fields)
        //        var allCourses = await _courseService.GetAllCoursesForManagerAsync();

        //        // Filtering
        //        IEnumerable<CourseForManagementDto> filtered = allCourses;

        //        if (!string.IsNullOrWhiteSpace(q))
        //        {
        //            var keyword = q.Trim().ToLower();
        //            filtered = filtered.Where(c =>
        //                (c.Name ?? "").ToLower().Contains(keyword) ||
        //                (c.Description ?? "").ToLower().Contains(keyword) ||
        //                (c.CreatedByName ?? "").ToLower().Contains(keyword)
        //            );
        //        }

        //        if (creatorId.HasValue)
        //        {
        //            filtered = filtered.Where(c => c.CreatedBy == creatorId.Value);
        //        }

        //        // Paging
        //        var total = filtered.Count();
        //        var items = filtered
        //            .Skip((page - 1) * pageSize)
        //            .Take(pageSize)
        //            .ToList();

        //        return Ok(new PagedResult<CourseForManagementDto>
        //        {
        //            Total = total,
        //            Items = items,
        //            Page = page,
        //            PageSize = pageSize
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error getting paginated courses");
        //        return StatusCode(500, "Internal server error");
        //    }
        //}


        /// <summary>
        /// Get courses by creator
        /// </summary>
        [HttpGet("creator/{userId}")]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<CourseDto>>> GetCoursesByCreator(int userId)
        {
            try
            {
                var courses = await _courseService.GetCoursesByCreatorAsync(userId);
                return Ok(courses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting courses by creator {UserId}", userId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get courses by user enrollment
        /// </summary>
        //[HttpGet("user/{userId}")]
        //[AllowAnonymous]
        //public async Task<ActionResult<IEnumerable<CourseDto>>> GetCoursesByUser(int userId)
        //{
        //    try
        //    {
        //        var courses = await _courseService.GetCoursesByUserEnrollmentAsync(userId);
        //        return Ok(courses);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error getting courses by user enrollment {UserId}", userId);
        //        return StatusCode(500, "Internal server error");
        //    }
        //}

        /// <summary>
        /// Get enrolled courses for current authenticated user (with paging + filter)
        /// </summary>
        [HttpGet("me")]
        [Authorize]
        [ProducesResponseType(typeof(PagedResult<MyEnrolledCourseDto>), 200)]
        public async Task<ActionResult<PagedResult<MyEnrolledCourseDto>>> GetMyEnrolledCourses(
            [FromQuery] string? q,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                // Lấy UserId từ JWT
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrEmpty(userIdClaim))
                    return Unauthorized("Không thể xác định người dùng.");

                if (!int.TryParse(userIdClaim, out int userId))
                    return Unauthorized("UserId không hợp lệ.");

                // Lấy danh sách khóa học mà user đang học
                var courses = await _courseService.GetMyEnrolledCoursesAsync(userId);

                var filtered = courses.AsEnumerable();

                // ============================
                //         FILTER
                // ============================
                if (!string.IsNullOrWhiteSpace(q))
                {
                    var keyword = q.Trim().ToLowerInvariant();

                    filtered = filtered.Where(c =>
                        (c.Name ?? "").ToLower().Contains(keyword) ||
                        (c.Description ?? "").ToLower().Contains(keyword) ||
                        (c.CreatedByName ?? "").ToLower().Contains(keyword)
                    );
                }

                // ============================
                //         PAGING
                // ============================
                if (page <= 0) page = 1;
                if (pageSize <= 0) pageSize = 20;

                var total = filtered.Count();

                var pagedItems = filtered
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                // ============================
                //       RETURN RESULT
                // ============================

                return Ok(new PagedResult<MyEnrolledCourseDto>
                {
                    Total = total,
                    Items = pagedItems,
                    Page = page,
                    PageSize = pageSize
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting enrolled courses for current user");
                return StatusCode(500, "Internal server error");
            }
        }



        /// <summary>
        /// Get course detail
        /// If user is authenticated, will check enrollment status
        /// Lecturer can view feedbacks and comments for their courses
        /// </summary>
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<CourseDto>> GetCourse(int id)
        {
            try
            {
                // Lấy userId từ JWT token nếu user đã đăng nhập
                int? userId = null;
                if (User.Identity?.IsAuthenticated == true)
                {
                    var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                    if (!string.IsNullOrEmpty(userIdClaim) && int.TryParse(userIdClaim, out int parsedUserId))
                    {
                        userId = parsedUserId;
                    }
                }

                var course = await _courseService.GetCourseByIdAsync(id, userId);
                if (course == null)
                    return NotFound();

                // Chỉ nhân viên (Employee) mới bị hạn chế xem tài liệu/quiz
                var isEmployeeOnly = !User.IsInRole("Admin") &&
                                     !User.IsInRole("Manager") &&
                                     !User.IsInRole("Lecturer");

                if (isEmployeeOnly)
                {
                    // Nếu chưa enroll thì ẩn Documents + Quiz
                    if (!course.IsEnrolled)
                    {
                        course.Documents = new List<DocumentDto>();
                        course.Quiz = null;
                    }
                }

                // Load feedbacks và comments nếu user là lecturer của course này hoặc Admin
                var isAdmin = User.IsInRole("Admin");
                var isLecturer = User.IsInRole("Lecturer");
                if (userId.HasValue && (isAdmin || (isLecturer && course.CreatedBy == userId.Value)))
                {
                    // Load feedbacks và comments cho lecturer
                    var feedbacks = await _feedbackService.GetFeedbacksByCourseIdAsync(id);
                    course.Feedbacks = feedbacks;
                    
                    // Lấy tất cả comments từ feedbacks (comments đã được include trong FeedbackDto)
                    var allComments = new List<CommentDto>();
                    foreach (var feedback in feedbacks)
                    {
                        if (feedback.Comments != null && feedback.Comments.Any())
                        {
                            allComments.AddRange(feedback.Comments);
                        }
                    }
                    course.Comments = allComments;
                }
                else
                {
                    // Không phải lecturer của course này, không hiển thị feedbacks và comments
                    course.Feedbacks = new List<FeedbackDto>();
                    course.Comments = new List<CommentDto>();
                }

                return Ok(course);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting course {CourseId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Create new course with optional image upload
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "Admin,Lecturer")]
        [RequestSizeLimit(10_000_000)] // 10MB limit cho ảnh course
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<CourseDto>> CreateCourse([FromForm] CreateCourseFormDto formDto)
        {
            try
            {
                // Lấy userId từ JWT
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Unauthorized("Không thể xác định người dùng.");
                }

                // Validate name
                if (string.IsNullOrWhiteSpace(formDto.Name))
                {
                    return BadRequest("Tên khóa học không được để trống");
                }

                if (!formDto.CourseTypeId.HasValue || formDto.CourseTypeId.Value <= 0)
                {
                    return BadRequest("CourseTypeId không được để trống");
                }

                if (!formDto.TargetLevelId.HasValue || formDto.TargetLevelId.Value <= 0)
                {
                    return BadRequest("TargetLevelId không được để trống");
                }

                if (string.IsNullOrWhiteSpace(formDto.Description))
                {
                    return BadRequest("Description cannot be left empty");
                }

                string? imageUrl = null;

                // Upload image nếu có
                if (formDto.Image != null && formDto.Image.Length > 0)
                {
                    // Validate file size (10MB max)
                    if (formDto.Image.Length > 10_000_000)
                    {
                        return BadRequest("File quá lớn. Kích thước tối đa là 10MB");
                    }

                    // Chỉ cho phép ảnh
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                    var extension = Path.GetExtension(formDto.Image.FileName).ToLower();
                    if (!allowedExtensions.Contains(extension))
                    {
                        return BadRequest($"Định dạng file không được hỗ trợ. Chỉ chấp nhận ảnh: {string.Join(", ", allowedExtensions)}");
                    }

                    // Upload ảnh lên Cloudinary
                    _logger.LogInformation("Uploading image for new course, file: {FileName}, size: {FileSize} bytes", 
                        formDto.Image.FileName, formDto.Image.Length);
                    
                    using var memoryStream = new MemoryStream();
                    using (var stream = formDto.Image.OpenReadStream())
                    {
                        await stream.CopyToAsync(memoryStream);
                    }
                    memoryStream.Position = 0;
                    
                    var uploadResult = await _cloudinaryService.UploadFileAsync(memoryStream, formDto.Image.FileName, "courses/images");
                    
                    if (string.IsNullOrEmpty(uploadResult.Url) || string.IsNullOrEmpty(uploadResult.PublicId))
                    {
                        _logger.LogError("Upload failed: URL or PublicId is empty. URL: {Url}, PublicId: {PublicId}", 
                            uploadResult.Url, uploadResult.PublicId);
                        return BadRequest("Upload ảnh lên Cloudinary thất bại. Vui lòng thử lại.");
                    }

                    imageUrl = uploadResult.Url;
                    _logger.LogInformation("Successfully uploaded image for new course: {ImageUrl}", imageUrl);
                }

                // Tạo CreateCourseDto
                var createCourseDto = new CreateCourseDto
                {
                    Name = formDto.Name.Trim(),
                    Description = string.IsNullOrWhiteSpace(formDto.Description) ? null : formDto.Description.Trim(),
                    CourseTypeId = formDto.CourseTypeId,
                    TargetLevelId = formDto.TargetLevelId,
                    Duration = formDto.Duration,
                    ImageUrl = imageUrl,
                    CreatedBy = userId
                };

                // Tạo course
                var course = await _courseService.CreateCourseAsync(createCourseDto);

                return CreatedAtAction(nameof(GetCourse), new { id = course.CourseId }, course);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating course");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Update course (lecturer only, no status change)
        /// </summary>
        [HttpPut("{id}")]
        [Authorize(Roles = "Lecturer")]
        [RequestSizeLimit(10_000_000)] // 10MB limit cho ảnh course
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UpdateCourse(int id, [FromForm] UpdateCourseFormDto formDto)
        {
            try
            {
                // Lấy userId từ JWT
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
                {
                    return Unauthorized("Không thể xác định người dùng.");
                }

                // Kiểm tra course có tồn tại không
                var course = await _uow.Courses.GetByIdAsync(id);
                if (course == null || course.IsDeleted)
                {
                    return NotFound("Course không tồn tại");
                }

                // Kiểm tra quyền: lecturer chỉ chỉnh course của mình
                if (userId != course.CreatedBy)
                {
                    return Forbid("Bạn chỉ có thể cập nhật course mà bạn đã tạo");
                }

                string? imageUrl = null;

                // Upload image nếu có
                if (formDto.image != null && formDto.image.Length > 0)
                {
                    // Validate file size (10MB max)
                    if (formDto.image.Length > 10_000_000)
                    {
                        return BadRequest("File quá lớn. Kích thước tối đa là 10MB");
                    }

                    // Chỉ cho phép ảnh
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                    var extension = Path.GetExtension(formDto.image.FileName).ToLower();
                    if (!allowedExtensions.Contains(extension))
                    {
                        return BadRequest($"Định dạng file không được hỗ trợ. Chỉ chấp nhận ảnh: {string.Join(", ", allowedExtensions)}");
                    }

                    // Xóa ảnh cũ nếu có
                    if (!string.IsNullOrEmpty(course.ImageUrl))
                    {
                        try
                        {
                            var oldPublicId = ExtractPublicIdFromUrl(course.ImageUrl);
                            if (!string.IsNullOrEmpty(oldPublicId))
                            {
                                _logger.LogInformation("Attempting to delete old image for course {CourseId}, publicId: {PublicId}", id, oldPublicId);
                                var deleted = await _cloudinaryService.DeleteFileAsync(oldPublicId);
                                if (deleted)
                                {
                                    _logger.LogInformation("Successfully deleted old image {PublicId} from Cloudinary for course {CourseId}", oldPublicId, id);
                                }
                                else
                                {
                                    _logger.LogWarning("Failed to delete old image {PublicId} from Cloudinary for course {CourseId}. Result: {Result}", 
                                        oldPublicId, id, deleted);
                                }
                            }
                            else
                            {
                                _logger.LogWarning("Could not extract publicId from URL {ImageUrl} for course {CourseId}", course.ImageUrl, id);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error deleting old image for course {CourseId}. ImageUrl: {ImageUrl}", id, course.ImageUrl);
                        }
                    }

                    // Upload ảnh mới lên Cloudinary
                    _logger.LogInformation("Uploading image for course {CourseId}, file: {FileName}, size: {FileSize} bytes", 
                        id, formDto.image.FileName, formDto.image.Length);
                    
                    using var memoryStream = new MemoryStream();
                    using (var stream = formDto.image.OpenReadStream())
                    {
                        await stream.CopyToAsync(memoryStream);
                    }
                    memoryStream.Position = 0;
                    
                    var uploadResult = await _cloudinaryService.UploadFileAsync(memoryStream, formDto.image.FileName, "courses/images");
                    
                    if (string.IsNullOrEmpty(uploadResult.Url) || string.IsNullOrEmpty(uploadResult.PublicId))
                    {
                        _logger.LogError("Upload failed: URL or PublicId is empty. URL: {Url}, PublicId: {PublicId}", 
                            uploadResult.Url, uploadResult.PublicId);
                        return BadRequest("Upload ảnh lên Cloudinary thất bại. Vui lòng thử lại.");
                    }

                    imageUrl = uploadResult.Url;
                    _logger.LogInformation("Successfully uploaded image for course {CourseId}: {ImageUrl}", id, imageUrl);
                }

                // Tạo UpdateCourseDto
                var updateCourseDto = new UpdateCourseDto
                {
                    Name = string.IsNullOrWhiteSpace(formDto.name) ? null : formDto.name.Trim(),
                    Description = string.IsNullOrWhiteSpace(formDto.description) ? null : formDto.description.Trim(),
                    CourseTypeId = formDto.courseTypeId,
                    TargetLevelId = formDto.targetLevelId,
                    Status = null, // Lecturer không được phép chỉnh trạng thái
                    Duration = formDto.duration,
                    // Chỉ set ImageUrl nếu có upload ảnh mới, nếu không thì service sẽ giữ nguyên ảnh cũ
                    ImageUrl = imageUrl
                };

                // Cập nhật course
                var updatedCourse = await _courseService.UpdateCourseAsync(id, updateCourseDto);
                if (updatedCourse == null)
                {
                    return NotFound();
                }

                return Ok(updatedCourse);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating course {CourseId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Update course status (Admin/Manager only)
        /// </summary>
        [HttpPatch("{id}/status")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<IActionResult> UpdateCourseStatus(int id, [FromBody] UpdateCourseStatusRequest request)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            var normalizedStatus = request.Status.Trim();
            if (normalizedStatus != CourseStatuses.Approved && normalizedStatus != CourseStatuses.Rejected)
            {
                return BadRequest("Admin/Manager chỉ có thể cập nhật sang Approved hoặc Rejected");
            }

            // Validate: Nếu status là Rejected thì phải có RejectionReason
            if (normalizedStatus == CourseStatuses.Rejected && string.IsNullOrWhiteSpace(request.RejectionReason))
            {
                return BadRequest("Vui lòng cung cấp lý do từ chối (RejectionReason) khi reject course");
            }

            try
            {
                // Kiểm tra status hiện tại của course để validate workflow
                var course = await _uow.Courses.GetByIdAsync(id);
                if (course == null || course.IsDeleted)
                {
                    return NotFound("Course không tồn tại");
                }

                var currentStatus = course.Status;

                // Workflow validation:
                // 1. Draft không được phép approve/reject trực tiếp, phải qua Pending
                if (currentStatus.Equals(CourseStatuses.Draft, StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest("Không thể approve/reject course đang ở trạng thái Draft. Course phải được submit (chuyển sang Pending) trước.");
                }

                // 2. Rejected không được phép chuyển trực tiếp sang Approved, phải qua Pending
                if (currentStatus.Equals(CourseStatuses.Rejected, StringComparison.OrdinalIgnoreCase) && 
                    normalizedStatus == CourseStatuses.Approved)
                {
                    return BadRequest("Không thể approve course đang ở trạng thái Rejected. Course phải được submit lại (chuyển sang Pending) trước.");
                }

                // 3. Chỉ cho phép approve/reject từ Pending hoặc Approved
                if (!currentStatus.Equals(CourseStatuses.Pending, StringComparison.OrdinalIgnoreCase) && 
                    !currentStatus.Equals(CourseStatuses.Approved, StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest($"Không thể cập nhật status từ '{currentStatus}' sang '{normalizedStatus}'. Chỉ có thể approve/reject course đang ở trạng thái Pending hoặc Approved.");
                }

                var updateDto = new UpdateCourseDto
                {
                    Status = normalizedStatus,
                    // Chỉ set RejectionReason khi status là Rejected, nếu Approved thì set null (bỏ qua giá trị gửi lên)
                    RejectionReason = normalizedStatus == CourseStatuses.Rejected 
                        ? request.RejectionReason?.Trim() 
                        : null
                };

                var updatedCourse = await _courseService.UpdateCourseAsync(id, updateDto);
                if (updatedCourse == null)
                {
                    return NotFound("Course không tồn tại");
                }

                return Ok(updatedCourse);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating status for course {CourseId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Submit course for approval (Lecturer only)
        /// </summary>
        [HttpPost("{id}/submit")]
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> SubmitCourse(int id)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var lecturerId))
                {
                    return Unauthorized("Không thể xác định người dùng.");
                }

                var course = await _courseService.SubmitCourseAsync(id, lecturerId);
                if (course == null)
                {
                    return NotFound("Course không tồn tại");
                }

                return Ok(course);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting course {CourseId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Delete course
        /// </summary>
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<IActionResult> DeleteCourse(int id)
        {
            try
            {
                var success = await _courseService.DeleteCourseAsync(id);
                if (!success)
                    return NotFound();

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting course {CourseId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get lessons by course
        /// </summary>
        [HttpGet("{courseId}/lessons")]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<LessonDto>>> GetLessonsByCourse(int courseId)
        {
            try
            {
                var lessons = await _courseService.GetLessonsByCourseAsync(courseId);
                return Ok(lessons);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting lessons for course {CourseId}", courseId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Create new lesson
        /// </summary>
        [HttpPost("{courseId}/lessons")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<IActionResult> CreateLesson(int courseId, [FromBody] CreateLessonRequest request)
        {
            try
            {
                // Validate input
                if (string.IsNullOrWhiteSpace(request.Title))
                    return BadRequest("Tiêu đề bài học không được để trống");

                // Lấy userId từ JWT (token sinh trong AuthService)
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrEmpty(userIdClaim))
                    return Unauthorized("Không thể xác định người tạo.");

                // Tạo DTO từ request
                var dto = new CreateLessonDto
                {
                    CourseId = courseId,
                    Title = request.Title,
                    Description = request.Description,
                    CreatedBy = int.Parse(userIdClaim)
                };

                var lesson = await _courseService.CreateLessonAsync(dto);
                return CreatedAtAction(nameof(GetLessonsByCourse), new { courseId = courseId }, lesson);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating lesson for course {CourseId}", courseId);
                return StatusCode(500, "Internal server error");
            }
        }

        // POST /api/course/{id}/upload-image
        //[HttpPost("{id}/upload-image")]
        //[Authorize(Roles = "Admin,Lecturer")]
        //[RequestSizeLimit(10_000_000)] // 10MB limit cho ảnh course
        //[Consumes("multipart/form-data")]
        //public async Task<ActionResult<CloudinaryUploadResult>> UploadImage(int id, IFormFile file)
        //{
        //    try
        //    {
        //        // Kiểm tra quyền: chỉ creator hoặc Admin mới có thể upload
        //        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        //        var isAdmin = User.IsInRole("Admin") || User.IsInRole("Lecturer");

        //        if (file == null || file.Length == 0)
        //        {
        //            return BadRequest("Không có file được upload");
        //        }

        //        // Validate file size (10MB max)
        //        if (file.Length > 10_000_000)
        //        {
        //            return BadRequest("File quá lớn. Kích thước tối đa là 10MB");
        //        }

        //        // Chỉ cho phép ảnh
        //        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        //        var extension = Path.GetExtension(file.FileName).ToLower();
        //        if (!allowedExtensions.Contains(extension))
        //        {
        //            return BadRequest($"Định dạng file không được hỗ trợ. Chỉ chấp nhận ảnh: {string.Join(", ", allowedExtensions)}");
        //        }

        //        // Kiểm tra course có tồn tại không
        //        var course = await _uow.Courses.GetByIdAsync(id);
        //        if (course == null || course.IsDeleted)
        //        {
        //            return NotFound("Course không tồn tại");
        //        }

        //        // Kiểm tra quyền: chỉ creator hoặc Admin mới có thể upload
        //        if (!isAdmin && (!string.IsNullOrEmpty(userIdClaim) && int.Parse(userIdClaim) != course.CreatedBy))
        //        {
        //            return Forbid("Bạn chỉ có thể upload ảnh cho course mà bạn đã tạo");
        //        }

        //        // Xóa ảnh cũ nếu có
        //        if (!string.IsNullOrEmpty(course.ImageUrl))
        //        {
        //            try
        //            {
        //                var oldPublicId = ExtractPublicIdFromUrl(course.ImageUrl);
        //                if (!string.IsNullOrEmpty(oldPublicId))
        //                {
        //                    await _cloudinaryService.DeleteFileAsync(oldPublicId);
        //                }
        //            }
        //            catch (Exception ex)
        //            {
        //                _logger.LogWarning(ex, "Không thể xóa ảnh cũ của course {CourseId}", id);
        //            }
        //        }

        //        // Upload ảnh mới
        //        _logger.LogInformation("Starting image upload for course {CourseId}, file: {FileName}, size: {FileSize} bytes", 
        //            id, file.FileName, file.Length);

        //        using var memoryStream = new MemoryStream();
        //        using (var stream = file.OpenReadStream())
        //        {
        //            await stream.CopyToAsync(memoryStream);
        //        }
        //        memoryStream.Position = 0;

        //        var uploadResult = await _cloudinaryService.UploadFileAsync(memoryStream, file.FileName, "courses/images");

        //        if (string.IsNullOrEmpty(uploadResult.Url) || string.IsNullOrEmpty(uploadResult.PublicId))
        //        {
        //            _logger.LogError("Upload failed: URL or PublicId is empty. URL: {Url}, PublicId: {PublicId}", 
        //                uploadResult.Url, uploadResult.PublicId);
        //            return BadRequest("Upload ảnh lên Cloudinary thất bại. Vui lòng thử lại.");
        //        }

        //        // Cập nhật ImageUrl cho course
        //        course.ImageUrl = uploadResult.Url;
        //        course.UpdatedAt = DateTime.
        //        ;
        //        await _uow.Courses.UpdateAsync(course);
        //        await _uow.SaveChangesAsync();

        //        _logger.LogInformation("Successfully uploaded image for course {CourseId}", id);

        //        return Ok(new
        //        {
        //            url = uploadResult.Url,
        //            publicId = uploadResult.PublicId,
        //            format = uploadResult.Format,
        //            bytes = uploadResult.Bytes,
        //            fileName = file.FileName,
        //            courseId = id
        //        });
        //    }
        //    catch (InvalidOperationException ex)
        //    {
        //        return BadRequest(ex.Message);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error uploading image for course {CourseId}", id);
        //        return StatusCode(500, "Lỗi khi upload ảnh course");
        //    }
        //}

        private string? ExtractPublicIdFromUrl(string url)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(url))
                    return null;

                // Cloudinary URL format examples:
                // https://res.cloudinary.com/{cloud_name}/image/upload/v1234567890/{folder}/{public_id}.{format}
                // https://res.cloudinary.com/{cloud_name}/image/upload/{transformations}/v1234567890/{folder}/{public_id}.{format}

                var uri = new Uri(url);
                var path = uri.AbsolutePath;

                // Tìm vị trí "upload"
                var uploadIndex = path.IndexOf("/upload/", StringComparison.OrdinalIgnoreCase);
                if (uploadIndex < 0)
                    return null;

                // Lấy phần sau "/upload/"
                var afterUpload = path.Substring(uploadIndex + 8); // 8 = length of "/upload/"

                // Tìm version pattern (v1234567890) và bỏ qua nó
                var versionPattern = System.Text.RegularExpressions.Regex.Match(afterUpload, @"^v\d+/");
                if (versionPattern.Success)
                {
                    afterUpload = afterUpload.Substring(versionPattern.Length);
                }

                // Bỏ extension ở cuối
                var lastDot = afterUpload.LastIndexOf('.');
                if (lastDot > 0)
                {
                    afterUpload = afterUpload.Substring(0, lastDot);
                }

                // Bỏ trailing slash nếu có
                afterUpload = afterUpload.TrimEnd('/');

                if (string.IsNullOrWhiteSpace(afterUpload))
                    return null;

                return afterUpload;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error extracting publicId from URL: {Url}", url);
                return null;
            }
        }
        /// <summary>
        /// Get courses created by current lecturer
        /// </summary>
        [HttpGet("lecturer/me")]
        [Authorize(Roles = "Lecturer,Admin")]
        public async Task<ActionResult<PagedResult<LecturerCourseDto>>> GetMyLecturerCourses(
            [FromQuery] string? q,
            [FromQuery] string? search, // New search parameter (prioritized over q)
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            try
            {
                // Lấy lecturerId từ JWT
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int lecturerId))
                    return Unauthorized("Không thể xác định giảng viên.");

                // Filter by keyword (prioritize search over q)
                var searchTerm = !string.IsNullOrWhiteSpace(search) ? search : q;

                var courses = await _courseService.GetLecturerCoursesAsync(lecturerId, pageNumber, pageSize, searchTerm);

                return Ok(courses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting lecturer courses");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get approved courses by lecturer ID
        /// </summary>
        [HttpGet("lecturer/{lecturerId}/approved")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<IEnumerable<LecturerCourseApproved>>> GetApprovedCoursesByLecturer(int lecturerId)
        {
            try
            {
                var courses = await _courseService.GetApprovedCoursesByLecturerAsync(lecturerId);
                return Ok(courses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting approved courses for lecturer {LecturerId}", lecturerId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get enrolled courses by employee ID
        /// </summary>
        [HttpGet("employee/{EmployeeId}/enrolled")]
        [Authorize(Roles = "Admin,Manager")]
        [ProducesResponseType(typeof(IEnumerable<EmployeeCourseEnrolled>), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<IEnumerable<EmployeeCourseEnrolled>>> GetEnrolledCoursesByEmployee(int EmployeeId)
        {
            try
            {
                // Kiểm tra user có tồn tại không
                var user = await _uow.Users.GetByIdAsync(EmployeeId);
                if (user == null || user.IsDeleted)
                {
                    return NotFound("Employee not found");
                }

                // Lấy danh sách courses mà employee đã enroll (không phải courses đã tạo)
                var courses = await _courseService.EmployeeCourseEnrolledForManagerAsync(EmployeeId);
                return Ok(courses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting courses by employee enrollment {EmployeeId}", EmployeeId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get courses view for user (simplified information)
        /// If user is authenticated, will check enrollment status
        /// For Employee: only show courses with level <= user's level
        /// </summary>
        [HttpGet("user/view")]
        [Authorize(Roles = "Lecturer,Admin,Manager,Employee")]
        public async Task<ActionResult<IEnumerable<UserCourseViewDto>>> GetUserCoursesView(
            [FromQuery] string? q,
            [FromQuery] string? search)
        {
            try
            {
                // Lấy userId từ JWT token nếu user đã đăng nhập
                int? userId = null;
                if (User.Identity?.IsAuthenticated == true)
                {
                    var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                    if (!string.IsNullOrEmpty(userIdClaim) && int.TryParse(userIdClaim, out int parsedUserId))
                    {
                        userId = parsedUserId;
                    }
                }

                var courses = await _courseService.GetUserCoursesViewAsync(userId);
                var filteredCourses = courses.ToList();

                // Filter by keyword (prioritize search over q)
                var searchTerm = !string.IsNullOrWhiteSpace(search) ? search : q;
                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    var keyword = searchTerm.Trim().ToLowerInvariant();
                    filteredCourses = filteredCourses.Where(c =>
                        (c.CourseName ?? "").ToLower().Contains(keyword) ||
                        (c.CreatorName ?? "").ToLower().Contains(keyword) ||
                        (c.Level ?? "").ToLower().Contains(keyword)
                    ).ToList();
                }

                // Filter by level for Employee role
                var isEmployee = User.IsInRole("Employee") && !User.IsInRole("Admin") && !User.IsInRole("Manager") && !User.IsInRole("Lecturer");
                if (isEmployee && userId.HasValue)
                {
                    // Lấy enrolled course IDs để check course "Rejected"
                    HashSet<int> enrolledCourseIdsForLevel = new HashSet<int>();
                    if (userId.HasValue)
                    {
                        var enrollments = await _uow.Enrollments
                            .GetQueryable()
                            .Where(e => e.UserId == userId.Value && !e.IsDeleted)
                            .Select(e => e.CourseId)
                            .ToListAsync();
                        enrolledCourseIdsForLevel = enrollments.ToHashSet();
                    }
                    
                    // Get current user's level
                    var user = await _uow.Users.GetByIdAsync(userId.Value);
                    if (user != null && user.LevelId.HasValue)
                    {
                        var userLevelId = user.LevelId.Value;
                        
                        // Get all courses to check TargetLevelId (bao gồm cả "Rejected" nếu đã enroll)
                        var allCourses = await _uow.Courses
                            .GetQueryable()
                            .Where(c => !c.IsDeleted && 
                                (c.Status == CourseStatuses.Approved || 
                                 (c.Status == CourseStatuses.Rejected && enrolledCourseIdsForLevel.Contains(c.CourseId))))
                            .Select(c => new { c.CourseId, c.TargetLevelId })
                            .ToListAsync();
                        
                        var courseLevelDict = allCourses.ToDictionary(c => c.CourseId, c => c.TargetLevelId);
                        
                        // Filter: only show courses with TargetLevelId <= user's LevelId or TargetLevelId is null
                        filteredCourses = filteredCourses.Where(c =>
                        {
                            if (courseLevelDict.TryGetValue(c.CourseId, out var targetLevelId))
                            {
                                return !targetLevelId.HasValue || targetLevelId.Value <= userLevelId;
                            }
                            return true; // Nếu không tìm thấy course, giữ lại (an toàn)
                        }).ToList();
                    }
                    else
                    {
                        // User chưa có level, chỉ hiển thị courses không yêu cầu level
                        // (bao gồm cả "Rejected" nếu đã enroll)
                        var allCourses = await _uow.Courses
                            .GetQueryable()
                            .Where(c => !c.IsDeleted && 
                                (c.Status == CourseStatuses.Approved || 
                                 (c.Status == CourseStatuses.Rejected && enrolledCourseIdsForLevel.Contains(c.CourseId))))
                            .Select(c => new { c.CourseId, c.TargetLevelId })
                            .ToListAsync();
                        
                        var courseLevelDict = allCourses.ToDictionary(c => c.CourseId, c => c.TargetLevelId);
                        
                        filteredCourses = filteredCourses.Where(c =>
                        {
                            if (courseLevelDict.TryGetValue(c.CourseId, out var targetLevelId))
                            {
                                return !targetLevelId.HasValue;
                            }
                            return true;
                        }).ToList();
                    }
                }

                return Ok(filteredCourses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user courses view");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get count of courses with Pending status
        /// </summary>
        [HttpGet("pending/count")]
        [Authorize(Roles = "Admin,Manager")]
        [ProducesResponseType(typeof(object), 200)]
        public async Task<ActionResult<object>> GetPendingCoursesCount()
        {
            try
            {
                var count = await _uow.Courses
                    .GetQueryable()
                    .CountAsync(c => !c.IsDeleted && c.Status == CourseStatuses.Pending);

                return Ok(new { count });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting pending courses count");
                return StatusCode(500, "Internal server error");
            }
        }


    }

}
