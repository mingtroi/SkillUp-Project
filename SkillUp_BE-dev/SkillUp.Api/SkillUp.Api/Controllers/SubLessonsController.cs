using System;
using System.IO;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.DTOs;
using SkillUp.Application.Services;
using SkillUp.Application.Interfaces;
using CloudinaryDotNet.Actions;

namespace SkillUp.Api.Controllers
{
    /// <summary>
    /// SubLesson Management
    /// APIs for managing sub-lessons
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Tags("Course Management")]
    public class SubLessonsController : ControllerBase
    {
        private readonly ISubLessonService _subLessonService;
        private readonly ICloudinaryService _cloudinaryService;
        private readonly ILogger<SubLessonsController> _logger;
        private readonly IUnitOfWork _uow;

        public SubLessonsController(ISubLessonService subLessonService, ICloudinaryService cloudinaryService, ILogger<SubLessonsController> logger, IUnitOfWork uow)
        {
            _subLessonService = subLessonService;
            _cloudinaryService = cloudinaryService;
            _logger = logger;
            _uow = uow;
        }

        /// <summary>
        /// Get sub-lesson detail
        /// </summary>
        [HttpGet("{subLessonId}")]
        [AllowAnonymous]
        //dùng để view sublesson theo sublesson id
        public async Task<ActionResult<SubLessonDto>> GetById(int subLessonId)
        {
            try
            {
                // truyền sublessonId vào service để tìm
                var subLesson = await _subLessonService.GetSubLessonByIdAsync(subLessonId);
                if (subLesson == null) return NotFound();
                return Ok(subLesson);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting sub-lesson {SubLessonId}", subLessonId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get sub-lessons by lesson
        /// </summary>
        [HttpGet("by-lesson/{lessonId}")]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<SubLessonDto>>> GetByLesson(int lessonId)
        {
            try
            {
                var subLessons = await _subLessonService.GetSubLessonsByLessonIdAsync(lessonId);
                return Ok(subLessons);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting sub-lessons for lesson {LessonId}", lessonId);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Lecturer")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(100_000_000)]
        //api tạo sublesson
        public async Task<ActionResult<SubLessonDto>> Create([FromForm] CreateSubLessonForm form)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(form.Title))
                    return BadRequest("Tiêu đề sub-lesson không được để trống");

                // Lấy user ID từ JWT token
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

                var dto = new CreateSubLessonDto
                {
                    LessonId = form.LessonId,
                    Title = form.Title,
                    Description = form.Description,
                    CreatedBy = userId // Tự động lấy từ user đang đăng nhập
                };

                // Tạo sublesson
                var created = await _subLessonService.CreateSubLessonAsync(dto);

                // Nếu có file thì
                // Tương tự như upload ảnh cua course
                if (form.File != null && form.File.Length > 0)
                {
                    using var memoryStream = new MemoryStream();
                    await form.File.CopyToAsync(memoryStream);
                    memoryStream.Position = 0;

                    //
                    var uploadResult = await _cloudinaryService.UploadFileAsync(
                        memoryStream, form.File.FileName, form.Folder ?? "sub-lessons"
                    );

                    if (string.IsNullOrEmpty(uploadResult.Url))
                    {
                        await _subLessonService.DeleteSubLessonAsync(created.Id);
                        return BadRequest("Upload file thất bại");
                    }

                    // Lấy Duration từ video (Cloudinary trả về giây, làm tròn lên)
                    int? durationInSeconds = null;
                    if (uploadResult.Duration.HasValue && uploadResult.Duration.Value > 0)
                    {
                        // Làm tròn lên để lưu dưới dạng số nguyên (giây)
                        durationInSeconds = (int)Math.Ceiling(uploadResult.Duration.Value);
                    }

                    created = await _subLessonService.UpdateSubLessonFileAsync(
                        created.Id,
                        uploadResult.Url,
                        uploadResult.PublicId,
                        durationInSeconds,
                        uploadResult.Bytes
                    );
                }

                return CreatedAtAction(nameof(GetById), new { subLessonId = created.Id }, created);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating sub-lesson");
                return StatusCode(500, "Internal server error");
            }
        }


        /// <summary>
        /// Update sub-lesson (same payload as create, optional file upload)
        /// </summary>
        [HttpPut("{subLessonId}")]
        [Authorize(Roles = "Admin,Lecturer")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(100_000_000)] // 100MB limit
        //API update cho sublesson, cũng vẫn truyền vào id của sublesson và cái form update(tương tự như course và lesson khi update
        public async Task<ActionResult<SubLessonDto>> Update([FromRoute] int subLessonId, [FromForm] UpdateSubLessonForm form)
        {
            try
            {
                // Bỏ qua validation error cho subLessonId từ form data (nếu có)
                // vì subLessonId đã được lấy từ route parameter
                if (ModelState.ContainsKey("subLessonId"))
                {
                    ModelState.Remove("subLessonId");
                }

                // Lấy entity trực tiếp từ database để đảm bảo có PublicId chính xác
                var existingEntity = await _uow.SubLessons.GetByIdAsync(subLessonId);
                if (existingEntity == null || existingEntity.IsDeleted)
                    return NotFound($"Sub-lesson {subLessonId} không tồn tại");
                //Dùng khi cần thao tác với entity (ví dụ: lấy PublicId để xóa file)


                var existing = await _subLessonService.GetSubLessonByIdAsync(subLessonId);
                if (existing == null)
                    return NotFound($"Sub-lesson {subLessonId} không tồn tại");
                // Dùng khi cần trả về cho client hoặc xử lý qua service layer



                // Xóa file cũ trên Cloudinary TRƯỚC KHI upload file mới (nếu có file mới)
                // Giống như logic trong UsersController - xóa TRƯỚC KHI update
                if (form.File != null && form.File.Length > 0)
                {
                    // Lấy PublicId từ entity (đảm bảo chính xác từ database)
                    var publicIdToDelete = existingEntity.PublicId;
                    var contentUrlToCheck = existingEntity.ContentUrl;
                    
                    _logger.LogInformation("Checking for old file to delete for sub-lesson {SubLessonId}. PublicId: {PublicId}, ContentUrl: {ContentUrl}", 
                        subLessonId, publicIdToDelete ?? "null", contentUrlToCheck ?? "null");
                    
                    // Nếu không có PublicId, thử extract từ ContentUrl
                    if (string.IsNullOrWhiteSpace(publicIdToDelete) && !string.IsNullOrWhiteSpace(contentUrlToCheck))
                    {
                        publicIdToDelete = ExtractPublicIdFromUrl(contentUrlToCheck);
                        _logger.LogInformation("Extracted PublicId from URL for sub-lesson {SubLessonId}: {PublicId}", subLessonId, publicIdToDelete ?? "null");
                    }
                    
                    if (!string.IsNullOrWhiteSpace(publicIdToDelete))
                    {
                        try
                        {
                            _logger.LogInformation("Deleting old file from Cloudinary for sub-lesson {SubLessonId}, publicId: {PublicId}", subLessonId, publicIdToDelete);
                            
                            // Sub-lesson thường là video, nên chỉ định ResourceType.Video để đảm bảo xóa đúng
                            // Thử xóa với ResourceType.Video trước
                            var deleted = await _cloudinaryService.DeleteFileAsync(publicIdToDelete, ResourceType.Video);
                            
                            // Nếu không thành công, thử xóa với ResourceType.Auto (mặc định)
                            if (!deleted)
                            {
                                _logger.LogInformation("Failed to delete with ResourceType.Video, trying with ResourceType.Auto for sub-lesson {SubLessonId}", subLessonId);
                                deleted = await _cloudinaryService.DeleteFileAsync(publicIdToDelete, null);
                            }
                            
                            if (deleted)
                            {
                                _logger.LogInformation("✓ Successfully deleted old file {PublicId} from Cloudinary for sub-lesson {SubLessonId}", publicIdToDelete, subLessonId);
                            }
                            else
                            {
                                _logger.LogWarning("✗ Failed to delete old file {PublicId} from Cloudinary for sub-lesson {SubLessonId}. File may not exist or already deleted.", 
                                    publicIdToDelete, subLessonId);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Exception while deleting old file for sub-lesson {SubLessonId}. PublicId: {PublicId}. Continuing with upload...", 
                                subLessonId, publicIdToDelete);
                        }
                    }
                    else
                    {
                        _logger.LogWarning("Cannot delete old file for sub-lesson {SubLessonId}: no PublicId found in database (PublicId: {PublicId}) or extractable from URL (ContentUrl: {ContentUrl})", 
                            subLessonId, existingEntity.PublicId ?? "null", existingEntity.ContentUrl ?? "null");
                    }
                }

                //update lại các trường thông tin
                var dto = new UpdateSubLessonDto
                {
                    Title = string.IsNullOrWhiteSpace(form.Title) ? existing.Title : form.Title,
                    Description = string.IsNullOrWhiteSpace(form.Description) ? existing.Description : form.Description,
                    Duration = existing.Duration,
                    OrderIndex = existing.OrderIndex,
                    ContentType = existing.ContentType,
                    ContentUrl = existing.ContentUrl,
                    PublicId = existing.PublicId,
                    FileSizeBytes = existing.FileSizeBytes
                };

                // gọi đến service để update
                var updated = await _subLessonService.UpdateSubLessonAsync(subLessonId, dto);

                // phần upload cái file mới, tương tự cái upload ảnh cho course
                if (form.File != null && form.File.Length > 0)
                {

                    // Upload file mới
                    using var memoryStream = new MemoryStream();
                    await form.File.CopyToAsync(memoryStream);
                    memoryStream.Position = 0;

                    var uploadResult = await _cloudinaryService.UploadFileAsync(
                        memoryStream, form.File.FileName, form.Folder ?? "sub-lessons"
                    );

                    if (string.IsNullOrEmpty(uploadResult.Url))
                    {
                        return BadRequest("Upload file thất bại");
                    }

                    int? durationInSeconds = null;
                    if (uploadResult.Duration.HasValue && uploadResult.Duration.Value > 0)
                    {
                        durationInSeconds = (int)Math.Ceiling(uploadResult.Duration.Value);
                    }

                    updated = await _subLessonService.UpdateSubLessonFileAsync(
                        subLessonId,
                        uploadResult.Url,
                        uploadResult.PublicId,
                        durationInSeconds,
                        uploadResult.Bytes
                    );
                }

                return Ok(updated);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating sub-lesson {SubLessonId}", subLessonId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Delete sub-lesson
        /// </summary>
        /// //api xóa sublesson
        [HttpDelete("{subLessonId}")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<IActionResult> Delete(int subLessonId)
        {
            try
            {
                //tìm kiếm lấy cái sublesson đấy bằng cách truyền id của cái sublesson đó vào
                var existing = await _subLessonService.GetSubLessonByIdAsync(subLessonId);
                if (existing == null) return NotFound();

                //gọi đến cái service để xóa
                await _subLessonService.DeleteSubLessonAsync(subLessonId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting sub-lesson {SubLessonId}", subLessonId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Reorder sub-lessons (drag and drop)
        /// </summary>
        [HttpPatch("reorder")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<IActionResult> ReorderSubLessons([FromBody] ReorderSubLessonsDto dto)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var isAdmin = User.IsInRole("Admin") || User.IsInRole("Lecturer");

                var lesson = await _uow.Lessons.GetByIdAsync(dto.LessonId);
                if (lesson == null || lesson.IsDeleted)
                {
                    return NotFound("Lesson không tồn tại");
                }

                if (!isAdmin && (!string.IsNullOrEmpty(userIdClaim) && int.TryParse(userIdClaim, out int userId) && lesson.CreatedBy != userId))
                {
                    return Forbid("Bạn chỉ có thể sắp xếp sub-lessons của lesson mà bạn đã tạo");
                }

                var success = await _subLessonService.ReorderSubLessonsAsync(dto);
                if (!success)
                {
                    return BadRequest("Không thể sắp xếp lại sub-lessons");
                }

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reordering sub-lessons for lesson {LessonId}", dto.LessonId);
                return StatusCode(500, "Internal server error");
            }
        }

        private string? ExtractPublicIdFromUrl(string url)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(url))
                    return null;

                // Cloudinary URL format examples:
                // https://res.cloudinary.com/{cloud_name}/image/upload/v1234567890/{folder}/{public_id}.{format}
                // https://res.cloudinary.com/{cloud_name}/video/upload/v1234567890/{folder}/{public_id}.{format}
                // https://res.cloudinary.com/{cloud_name}/raw/upload/v1234567890/{folder}/{public_id}.{format}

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
    }
}

