using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.DTOs;
using SkillUp.Application.Services;
using SkillUp.Application.Interfaces;

namespace SkillUp.Api.Controllers
{
    /// <summary>
    /// Lesson Management
    /// APIs for managing lessons
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Tags("Course Management")]
    public class LessonsController : ControllerBase
    {
        private readonly ILessonService _lessonService;
        private readonly ICloudinaryService _cloudinaryService;
        private readonly ILogger<LessonsController> _logger;
        private readonly IUnitOfWork _uow;

        public LessonsController(ILessonService lessonService, ICloudinaryService cloudinaryService, ILogger<LessonsController> logger, IUnitOfWork uow)
        {
            _lessonService = lessonService;
            _cloudinaryService = cloudinaryService;
            _logger = logger;
            _uow = uow;
        }

        /// <summary>
        /// Get lesson detail
        /// </summary>
        [HttpGet("{lessonId}")]
        [AllowAnonymous]
        public async Task<ActionResult<LessonDto>> GetById(int lessonId)
        {
            try
            {
                var lesson = await _lessonService.GetLessonByIdAsync(lessonId);
                if (lesson == null) return NotFound();
                return Ok(lesson);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting lesson {LessonId}", lessonId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get lessons by course
        /// </summary>
        //[HttpGet("by-course/{courseId}")]
        //[AllowAnonymous]
        //public async Task<ActionResult<IEnumerable<LessonDto>>> GetByCourse(int courseId)
        //{
        //    try
        //    {
        //        var lessons = await _lessonService.GetLessonsByCourseIdAsync(courseId);
        //        return Ok(lessons);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error getting lessons for course {CourseId}", courseId);
        //        return StatusCode(500, "Internal server error");
        //    }
        //}

        /// <summary>
        /// Update lesson with optional file upload
        /// </summary>
        [HttpPut("{lessonId}")]
        [Authorize(Roles = "Admin,Lecturer")]
        [RequestSizeLimit(80_000_000)] // 500MB limit
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<LessonDto>> Update(int lessonId, [FromForm] UpdateLessonFormDto formDto)
        {
            try
            {
                // Lấy userId từ JWT
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var isAdmin = User.IsInRole("Admin") || User.IsInRole("Lecturer");

                // Kiểm tra lesson có tồn tại không
                var lesson = await _uow.Lessons.GetByIdAsync(lessonId);
                if (lesson == null || lesson.IsDeleted)
                {
                    return NotFound("Lesson không tồn tại");
                }

                // Kiểm tra quyền: chỉ creator hoặc Admin mới có thể update
                if (!isAdmin && (!string.IsNullOrEmpty(userIdClaim) && int.TryParse(userIdClaim, out int userId) && userId != lesson.CreatedBy))
                {
                    return Forbid("Bạn chỉ có thể cập nhật lesson mà bạn đã tạo");
                }

                string? fileUrl = null;
                string? publicId = null;

                //vì hiện tại lesson chỉ update các trường đó là Title và Description cho nên cái phần upload này tạm thời không dùng đến nhé







                // hiện tại đang không sử dụng đến
                // Xóa file cũ nếu có upload file mới
                bool shouldDeleteOldFile = formDto.File != null && formDto.File.Length > 0;
                
                if (shouldDeleteOldFile)
                {
                    string? publicIdToDelete = null;
                    
                    // Ưu tiên dùng PublicId từ database
                    if (!string.IsNullOrEmpty(lesson.PublicId))
                    {
                        publicIdToDelete = lesson.PublicId;
                    }
                    // Nếu không có PublicId, thử extract từ Url
                    else if (!string.IsNullOrEmpty(lesson.Url))
                    {
                        publicIdToDelete = ExtractPublicIdFromUrl(lesson.Url);
                        if (string.IsNullOrEmpty(publicIdToDelete))
                        {
                            _logger.LogWarning("Could not extract publicId from URL {Url} for lesson {LessonId}", lesson.Url, lessonId);
                        }
                    }
                    
                    // Xóa file nếu có publicId
                    if (!string.IsNullOrEmpty(publicIdToDelete))
                    {
                        try
                        {
                            _logger.LogInformation("Attempting to delete old file for lesson {LessonId}, publicId: {PublicId}", lessonId, publicIdToDelete);
                            var deleted = await _cloudinaryService.DeleteFileAsync(publicIdToDelete);
                            if (deleted)
                            {
                                _logger.LogInformation("Successfully deleted old file {PublicId} from Cloudinary for lesson {LessonId}", publicIdToDelete, lessonId);
                            }
                            else
                            {
                                _logger.LogWarning("Failed to delete old file {PublicId} from Cloudinary for lesson {LessonId}. Result: {Result}", 
                                    publicIdToDelete, lessonId, deleted);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error deleting old file for lesson {LessonId}. PublicId: {PublicId}", lessonId, publicIdToDelete);
                        }
                    }
                    else
                    {
                        _logger.LogWarning("Cannot delete old file for lesson {LessonId}: no PublicId found in database or URL", lessonId);
                    }
                }

                // Upload file mới nếu có
                if (formDto.File != null && formDto.File.Length > 0)
                {
                    // check size cuar file , chỉ được phép dưới 80mb
                    if (formDto.File.Length > 80_000_000)
                    {
                        return BadRequest("File quá lớn. Kích thước tối đa là 80MB");
                    }

                    // Validate file extension
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".mp4", ".avi", ".mov", ".wmv", ".flv", ".webm" };
                    var extension = Path.GetExtension(formDto.File.FileName).ToLower();
                    if (!allowedExtensions.Contains(extension))
                    {
                        return BadRequest($"Định dạng file không được hỗ trợ. Các định dạng được hỗ trợ: {string.Join(", ", allowedExtensions)}");
                    }

                    // Upload file mới lên Cloudinary
                    _logger.LogInformation("Uploading file for lesson {LessonId}, file: {FileName}, size: {FileSize} bytes, extension: {Extension}", 
                        lessonId, formDto.File.FileName, formDto.File.Length, extension);
                    
                    try
                    {
                        using var memoryStream = new MemoryStream();
                        using (var stream = formDto.File.OpenReadStream())
                        {
                            await stream.CopyToAsync(memoryStream);
                        }
                        memoryStream.Position = 0;
                        
                        _logger.LogInformation("MemoryStream created, length: {Length}, position: {Position}", memoryStream.Length, memoryStream.Position);
                        
                        var uploadResult = await _cloudinaryService.UploadFileAsync(memoryStream, formDto.File.FileName, "lessons");
                        
                        _logger.LogInformation("Upload result received - URL: {Url}, PublicId: {PublicId}, Format: {Format}, Bytes: {Bytes}", 
                            uploadResult?.Url, uploadResult?.PublicId, uploadResult?.Format, uploadResult?.Bytes);
                        
                        if (uploadResult == null)
                        {
                            _logger.LogError("Upload failed: uploadResult is null for lesson {LessonId}", lessonId);
                            return BadRequest("Upload file lên Cloudinary thất bại: Không nhận được kết quả từ Cloudinary.");
                        }
                        
                        if (string.IsNullOrEmpty(uploadResult.Url) || string.IsNullOrEmpty(uploadResult.PublicId))
                        {
                            _logger.LogError("Upload failed: URL or PublicId is empty. URL: {Url}, PublicId: {PublicId}, Format: {Format}", 
                                uploadResult.Url, uploadResult.PublicId, uploadResult.Format);
                            return BadRequest("Upload file lên Cloudinary thất bại. URL hoặc PublicId trống. Vui lòng kiểm tra file và thử lại.");
                        }

                        fileUrl = uploadResult.Url;
                        publicId = uploadResult.PublicId;
                        _logger.LogInformation("Successfully uploaded file for lesson {LessonId}: {FileUrl}, PublicId: {PublicId}", lessonId, fileUrl, publicId);
                    }
                    catch (InvalidOperationException ex)
                    {
                        _logger.LogError(ex, "InvalidOperationException when uploading file for lesson {LessonId}: {Message}", lessonId, ex.Message);
                        return BadRequest($"Upload file lên Cloudinary thất bại: {ex.Message}");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Unexpected error when uploading file for lesson {LessonId}: {Message}", lessonId, ex.Message);
                        return StatusCode(500, $"Lỗi không mong đợi khi upload file: {ex.Message}");
                    }
                }
                // kết thúc phần update file





                /// đây mới là phần update lesson chính
                // Tạo UpdateLessonDto
                var updateLessonDto = new UpdateLessonDto
                {
                    // Chỉ cập nhật Title nếu có giá trị, nếu không thì để null để service giữ nguyên
                    Title = string.IsNullOrWhiteSpace(formDto.Title) ? null : formDto.Title.Trim(),
                    Description = string.IsNullOrWhiteSpace(formDto.Description) ? null : formDto.Description.Trim(),
                    // Nếu có upload file mới, dùng file mới. Nếu không, để null để service giữ nguyên file cũ
                    Url = fileUrl,
                    PublicId = publicId,
                    // OrderIndex không được cập nhật qua API này, sử dụng API reorder riêng
                    OrderIndex = null
                };

                // Cập nhật lesson
                // gọi đến cái service lesson để , truyền vào cái id của lesson và cái updateLessonDto ( cái phần này thực ra là chỉ update mỗi cái tilte và description thôi)
                var updatedLesson = await _lessonService.UpdateLessonAsync(lessonId, updateLessonDto);
                if (updatedLesson == null)
                {
                    return NotFound();
                }

                return Ok(updatedLesson);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating lesson {LessonId}", lessonId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Delete lesson
        /// </summary>
        [HttpDelete("{lessonId}")]
        [Authorize(Roles = "Admin,Lecturer")]
        // cũng vẫn truyền idlesson vào( tương tự như cái api delete course)
        public async Task<IActionResult> Delete(int lessonId)
        {
            try
            {
                // tìm kiếm đến cái lesson cần xóa
                var existing = await _lessonService.GetLessonByIdAsync(lessonId);
                if (existing == null) return NotFound();

                //tìm thấy thì gọi đến service để xóa lesson
                await _lessonService.DeleteLessonAsync(lessonId);
                // xóa thành công thì trả về no content( không có nội dung gì cả)
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting lesson {LessonId}", lessonId);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpPost("upload")]
        [Authorize(Roles = "Admin,Lecturer")]
        [RequestSizeLimit(80_000_000)] // 500MB limit
        public async Task<ActionResult<CloudinaryUploadResult>> UploadFile(IFormFile file, [FromQuery] int? lessonId = null, [FromQuery] string? folder = null)
        {
            try
            {
                if (file == null || file.Length == 0)
                {
                    return BadRequest("Không có file được upload");
                }

                // Nếu có lessonId, kiểm tra lesson có tồn tại không TRƯỚC KHI upload
                if (lessonId.HasValue)
                {
                    var lesson = await _lessonService.GetLessonByIdAsync(lessonId.Value);
                    if (lesson == null)
                    {
                        _logger.LogWarning("Lesson {LessonId} không tồn tại, từ chối upload file", lessonId.Value);
                        return BadRequest($"Lesson với ID {lessonId.Value} không tồn tại. Không thể upload file.");
                    }
                }

                // Validate file size (500MB max)
                if (file.Length > 80_000_000)
                {
                    return BadRequest("File quá lớn. Kích thước tối đa là 500MB");
                }

                // Validate file extension
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".mp4", ".avi", ".mov", ".wmv", ".flv", ".webm" };
                var extension = Path.GetExtension(file.FileName).ToLower();
                if (!allowedExtensions.Contains(extension))
                {
                    return BadRequest($"Định dạng file không được hỗ trợ. Các định dạng được hỗ trợ: {string.Join(", ", allowedExtensions)}");
                }

                // Copy stream vào MemoryStream để đảm bảo Cloudinary có thể đọc được
                _logger.LogInformation("Starting upload for file {FileName}, size: {FileSize} bytes", file.FileName, file.Length);
                
                using var memoryStream = new MemoryStream();
                using (var stream = file.OpenReadStream())
                {
                    await stream.CopyToAsync(memoryStream);
                }
                memoryStream.Position = 0;
                
                var uploadResult = await _cloudinaryService.UploadFileAsync(memoryStream, file.FileName, folder ?? "lessons");
                
                _logger.LogInformation("Upload result - URL: {Url}, PublicId: {PublicId}, Format: {Format}, Bytes: {Bytes}", 
                    uploadResult.Url, uploadResult.PublicId, uploadResult.Format, uploadResult.Bytes);

                // Validate upload result
                if (string.IsNullOrEmpty(uploadResult.Url) || string.IsNullOrEmpty(uploadResult.PublicId))
                {
                    _logger.LogError("Upload failed: URL or PublicId is empty. URL: {Url}, PublicId: {PublicId}", 
                        uploadResult.Url, uploadResult.PublicId);
                    return BadRequest("Upload file lên Cloudinary thất bại. Vui lòng kiểm tra cấu hình Cloudinary hoặc thử lại.");
                }

                // Nếu có lessonId, tự động cập nhật lesson với url và publicId
                if (lessonId.HasValue)
                {
                    try
                    {
                        _logger.LogInformation("Updating lesson {LessonId} with URL: {Url}, PublicId: {PublicId}", 
                            lessonId.Value, uploadResult.Url, uploadResult.PublicId);
                        await _lessonService.UpdateLessonFileAsync(lessonId.Value, uploadResult.Url, uploadResult.PublicId);
                        _logger.LogInformation("Successfully updated lesson {LessonId}", lessonId.Value);
                    }
                    catch (InvalidOperationException ex)
                    {
                        _logger.LogError(ex, "Lỗi khi cập nhật lesson {LessonId} sau khi upload file", lessonId.Value);
                        return BadRequest($"File đã upload thành công nhưng không thể cập nhật lesson {lessonId.Value}: {ex.Message}");
                    }
                }

                return Ok(new
                {
                    url = uploadResult.Url,
                    publicId = uploadResult.PublicId,
                    format = uploadResult.Format,
                    bytes = uploadResult.Bytes,
                    duration = uploadResult.Duration,
                    width = uploadResult.Width,
                    height = uploadResult.Height,
                    fileName = file.FileName,
                    lessonId = lessonId
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading file {FileName}", file?.FileName);
                return StatusCode(500, "Lỗi khi upload file lên Cloudinary");
            }
        }

        //[HttpGet("file/{publicId}/verify")]
        //[AllowAnonymous]
        //public async Task<IActionResult> VerifyFile(string publicId)
        //{
        //    try
        //    {
        //        var fileInfo = await _cloudinaryService.GetFileInfoAsync(publicId);
        //        if (fileInfo == null)
        //        {
        //            return NotFound(new { message = "File không tồn tại trên Cloudinary", publicId });
        //        }

        //        return Ok(new
        //        {
        //            exists = true,
        //            publicId = fileInfo.PublicId,
        //            url = fileInfo.Url,
        //            format = fileInfo.Format,
        //            bytes = fileInfo.Bytes,
        //            width = fileInfo.Width,
        //            height = fileInfo.Height,
        //            resourceType = fileInfo.ResourceType,
        //            createdAt = fileInfo.CreatedAt,
        //            message = "File đã tồn tại trên Cloudinary"
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error verifying file {PublicId}", publicId);
        //        return StatusCode(500, "Lỗi khi kiểm tra file trên Cloudinary");
        //    }
        //}

        //[HttpDelete("file/{publicId}")]
        //[Authorize(Roles = "Admin,Lecturer")]
        //public async Task<IActionResult> DeleteFile(string publicId)
        //{
        //    try
        //    {
        //        var result = await _cloudinaryService.DeleteFileAsync(publicId);
        //        if (result)
        //        {
        //            return Ok(new { message = "File đã được xóa thành công" });
        //        }
        //        return BadRequest("Không thể xóa file");
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error deleting file {PublicId}", publicId);
        //        return StatusCode(500, "Lỗi khi xóa file từ Cloudinary");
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
        /// <summary>
        /// Reorder lessons (drag and drop)
        /// </summary>
        [HttpPatch("reorder")]
        [Authorize(Roles = "Admin,Lecturer")]
        // được dùng để đổi vị trí giữa các lesson với nhau trong cùng một course
        public async Task<IActionResult> ReorderLessons([FromBody] ReorderLessonsDto dto)
        {
            try
            {
                // Lấy userId từ JWT
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                // kiểm tra xem user có phải admin hoặc lecturer không
                var isAdmin = User.IsInRole("Admin") || User.IsInRole("Lecturer");

                // Kiểm tra course có tồn tại không
                var course = await _uow.Courses.GetByIdAsync(dto.CourseId);
                if (course == null || course.IsDeleted)
                {
                    return NotFound("Khóa học không tồn tại");
                }

                // Kiểm tra quyền: chỉ creator hoặc Admin mới có thể reorder
                if (!isAdmin && (!string.IsNullOrEmpty(userIdClaim) && int.TryParse(userIdClaim, out int userId) && userId != course.CreatedBy))
                {
                    return Forbid("Bạn chỉ có thể sắp xếp lại lessons của khóa học mà bạn đã tạo");
                }

                //gọi đến service để thực hiện sắp xếp lại lesson
                var success = await _lessonService.ReorderLessonsAsync(dto);
                if (!success)
                {
                    return BadRequest("Không thể sắp xếp lại lessons");
                }

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reordering lessons for course {CourseId}", dto.CourseId);
                return StatusCode(500, "Internal server error");
            }
        }
    }
}


