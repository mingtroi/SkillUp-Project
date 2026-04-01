using System.Security.Claims;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.DTOs;
using SkillUp.Application.Services;
using SkillUp.Application.Interfaces;
using SkillUp.Api.Models;

namespace SkillUp.Api.Controllers
{
    /// <summary>
    /// Document Management
    /// APIs for managing course documents
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Tags("Document Management")]
    public class DocumentsController : ControllerBase
    {
        private readonly IDocumentService _documentService;
        private readonly IStorageService _storageService;
        private readonly ILogger<DocumentsController> _logger;
        private readonly IUnitOfWork _uow;

        public DocumentsController(
            IDocumentService documentService,
            IStorageService storageService,
            ILogger<DocumentsController> logger,
            IUnitOfWork uow)
        {
            _documentService = documentService;
            _storageService = storageService;
            _logger = logger;
            _uow = uow;
        }

        /// <summary>
        /// Get all documents by course ID
        /// </summary>
        [HttpGet("course/{courseId}")]
        [AllowAnonymous]
        // được dùng để hiển thị danh sách documents trong course detail
        // hàm này phải truyền cái courseId vào
        public async Task<ActionResult<IEnumerable<DocumentDto>>> GetDocumentsByCourse(int courseId)
        {
            try
            {
                // gọi đến service để lấy danh sách documents
                var documents = await _documentService.GetDocumentsByCourseAsync(courseId);
                return Ok(documents);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting documents for course {CourseId}", courseId);
                return StatusCode(500, "Lỗi khi lấy danh sách documents");
            }
        }

        /// <summary>
        /// Get document by ID
        /// </summary>
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<DocumentDto>> GetDocument(int id)
        {
            try
            {
                var document = await _documentService.GetDocumentByIdAsync(id);
                if (document == null)
                {
                    return NotFound("Document không tồn tại");
                }
                return Ok(document);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting document {DocumentId}", id);
                return StatusCode(500, "Lỗi khi lấy document");
            }
        }

        /// <summary>
        /// Upload document for a course
        /// </summary>
        //[HttpPost("upload")]
        //[Authorize(Roles = "Admin,Lecturer")]
        //[RequestSizeLimit(100_000_000)] // 100MB limit cho documents
        //[Consumes("multipart/form-data")]
        //public async Task<ActionResult<DocumentDto>> UploadDocument([FromForm] UploadDocumentForm form)
        //{
        //    try
        //    {
        //        // Kiểm tra quyền: chỉ creator hoặc Admin/Lecturer mới có thể upload
        //        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        //        var isAdmin = User.IsInRole("Admin") || User.IsInRole("Lecturer");

        //        if (form.File == null || form.File.Length == 0)
        //        {
        //            return BadRequest("Không có file được upload");
        //        }

        //        // Validate file size (100MB max)
        //        if (form.File.Length > 100_000_000)
        //        {
        //            return BadRequest("File quá lớn. Kích thước tối đa là 100MB");
        //        }

        //        // Validate file extension - chỉ cho phép documents
        //        var allowedExtensions = new[] { ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx", ".txt", ".rtf" };
        //        var extension = Path.GetExtension(form.File.FileName).ToLower();
        //        if (!allowedExtensions.Contains(extension))
        //        {
        //            return BadRequest($"Định dạng file không được hỗ trợ. Các định dạng được hỗ trợ: {string.Join(", ", allowedExtensions)}");
        //        }

        //        // Kiểm tra course có tồn tại không
        //        var course = await _uow.Courses.GetByIdAsync(form.CourseId);
        //        if (course == null || course.IsDeleted)
        //        {
        //            return NotFound("Course không tồn tại");
        //        }

        //        // Kiểm tra quyền: chỉ creator hoặc Admin/Lecturer mới có thể upload
        //        if (!isAdmin && (!string.IsNullOrEmpty(userIdClaim) && int.Parse(userIdClaim) != course.CreatedBy))
        //        {
        //            return Forbid("Bạn chỉ có thể upload document cho course mà bạn đã tạo");
        //        }

        //        // Upload file lên Azure Blob Storage
        //        _logger.LogInformation("Starting upload for document {FileName}, size: {FileSize} bytes, courseId: {CourseId}",
        //            form.File.FileName, form.File.Length, form.CourseId);

        //        using var memoryStream = new MemoryStream();
        //        using (var stream = form.File.OpenReadStream())
        //        {
        //            await stream.CopyToAsync(memoryStream);
        //        }
        //        memoryStream.Position = 0;

        //        var uploadResult = await _storageService.UploadFileAsync(memoryStream, form.File.FileName, "documents");

        //        _logger.LogInformation("Upload result - URL: {Url}, FilePath: {FilePath}, Format: {Format}, Bytes: {Bytes}",
        //            uploadResult.Url, uploadResult.FilePath, uploadResult.Format, uploadResult.Bytes);

        //        // Validate upload result
        //        if (string.IsNullOrEmpty(uploadResult.Url) || string.IsNullOrEmpty(uploadResult.FilePath))
        //        {
        //            _logger.LogError("Upload failed: URL or FilePath is empty. URL: {Url}, FilePath: {FilePath}",
        //                uploadResult.Url, uploadResult.FilePath);
        //            return BadRequest("Upload file lên Azure Blob Storage thất bại. Vui lòng kiểm tra cấu hình Azure Storage hoặc thử lại.");
        //        }

        //        // Tạo document record trong database
        //        var createDto = new CreateDocumentDto
        //        {
        //            CourseId = form.CourseId,
        //            FileName = form.File.FileName,
        //            FileType = extension.TrimStart('.').ToUpper(), // pdf, doc, docx, etc.
        //            FileSize = form.File.Length,
        //            FileUrl = uploadResult.Url,
        //            PublicId = uploadResult.FilePath // Lưu file path vào PublicId field (có thể đổi tên field sau)
        //        };

        //        var createdBy = int.Parse(userIdClaim ?? "0");
        //        var document = await _documentService.CreateDocumentAsync(createDto, createdBy);

        //        _logger.LogInformation("Successfully created document {DocumentId} for course {CourseId}", document.DocumentId, form.CourseId);

        //        return CreatedAtAction(nameof(GetDocument), new { id = document.DocumentId }, document);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error uploading document for course {CourseId}", form.CourseId);
        //        return StatusCode(500, "Lỗi khi upload document");
        //    }
        //}

        /// <summary>
        /// Upload multiple documents for a course
        /// </summary>
        [HttpPost("upload-multiple")]
        [Authorize(Roles = "Admin,Lecturer")]
        [RequestSizeLimit(200_000_000)] // 200MB limit cho tổng tất cả files (để hỗ trợ upload nhiều files 100MB)
        [Consumes("multipart/form-data")]
        // hàm này dùng để upload nhiều document cùng lúc cho một course
        // vì thế cho nên cần truyền vào courseId và một list các files
        public async Task<ActionResult<object>> UploadMultipleDocuments([FromForm] UploadMultipleDocumentsForm form)
        {
            try
            {
                // Kiểm tra quyền: Lecturer mới có thể upload
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var isAdmin = User.IsInRole("Admin") || User.IsInRole("Lecturer");

                if (form.Files == null || form.Files.Count == 0)
                {
                    return BadRequest("Không có file nào được upload");
                }

                // Kiểm tra course có tồn tại không
                var course = await _uow.Courses.GetByIdAsync(form.CourseId);
                if (course == null || course.IsDeleted)
                {
                    return NotFound("Course không tồn tại");
                }

                // Kiểm tra quyền: chỉ creator hoặc Admin/Lecturer mới có thể upload
                if (!isAdmin && (!string.IsNullOrEmpty(userIdClaim) && int.Parse(userIdClaim) != course.CreatedBy))
                {
                    return Forbid("Bạn chỉ có thể upload document cho course mà bạn đã tạo");
                }



                // lên danh sách định danh các định dạng các kiểu document được phép cho upload lên
                var allowedExtensions = new[] { ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx", ".txt", ".rtf" };
                // lấy ra userId của người upload
                var createdBy = int.Parse(userIdClaim ?? "0");
                // tạo cái result để cho các file upload thành công
                var results = new List<object>();
                // và cái errors cho các file upload failed
                var errors = new List<object>();

                _logger.LogInformation("Starting batch upload for {FileCount} files, courseId: {CourseId}",
                    form.Files.Count, form.CourseId);

                // Xử lý từng file upload
                foreach (var file in form.Files)
                {
                    try
                    {
                        // sử dụng cái biến error cho việc lưu lại các file bị failed
                        // nghĩa là nếu null hoặc rỗng thì cho vào cái error
                        if (file == null || file.Length == 0)
                        {
                            errors.Add(new
                            {
                                fileName = file?.FileName ?? "Unknown",
                                error = "File rỗng hoặc không hợp lệ"
                            });
                            continue;
                        }

                        // Validate file size (100MB max per file)
                        //nếu mà file mà quá lớn, >100 thì cũng cho vào trong cái error nốt
                        if (file.Length > 100_000_000)
                        {
                            errors.Add(new
                            {
                                fileName = file.FileName,
                                error = $"File quá lớn. Kích thước tối đa là 100MB (file này: {file.Length / 1024 / 1024}MB)"
                            });
                            continue;
                        }

                        // Validate file extension
                        // kiểm tra đinh dạng cho file
                        // tạo biến extension để chuyển hết về chữ cái thường
                        var extension = Path.GetExtension(file.FileName).ToLower();
                        //nếu như không có trong danh sách được phép thì cũng cho vào trong cái error
                        // danh sách được phép là allowedExtensions nhé
                        if (!allowedExtensions.Contains(extension))
                        {
                            errors.Add(new
                            {
                                fileName = file.FileName,
                                error = $"Định dạng file không được hỗ trợ. Các định dạng được hỗ trợ: {string.Join(", ", allowedExtensions)}"
                            });
                            continue;
                        }

                        // Upload file lên Azure Blob Storage
                        _logger.LogInformation("Uploading file {FileName}, size: {FileSize} bytes",
                            file.FileName, file.Length);

                        using var memoryStream = new MemoryStream();
                        using (var stream = file.OpenReadStream())
                        {
                            await stream.CopyToAsync(memoryStream);
                        }
                        memoryStream.Position = 0;

                        // gọi đến service để upload file lên azure blob storage
                        var uploadResult = await _storageService.UploadFileAsync(memoryStream, file.FileName, "documents");

                        // Kiểm tra xem Url và FilePath có giá trị hay không
                        if (string.IsNullOrEmpty(uploadResult.Url) || string.IsNullOrEmpty(uploadResult.FilePath))
                        {
                            _logger.LogError("Upload failed for {FileName}: URL or FilePath is empty", file.FileName);
                            errors.Add(new
                            {
                                fileName = file.FileName,
                                error = "Upload file lên Azure Blob Storage thất bại"
                            });
                            continue;
                        }

                        // Tạo document record trong database
                        var createDto = new CreateDocumentDto
                        {
                            CourseId = form.CourseId, // là Id của course
                            FileName = file.FileName, // tên file
                            FileType = extension.TrimStart('.').ToUpper(), //định dạng file
                            FileSize = file.Length, // kích thước của file
                            FileUrl = uploadResult.Url, // đây là cái url của azure
                            PublicId = uploadResult.FilePath // Lưu file path vào PublicId field ( thực chất ra là cái filePath trong azure(cái service UploadFileAsync))
                        };

                        // gọi đến cái document service để tạo mới document 
                        var document = await _documentService.CreateDocumentAsync(createDto, createdBy);

                        _logger.LogInformation("Successfully uploaded document {DocumentId} - {FileName}",
                            document.DocumentId, file.FileName);

                        // Thêm vào kết quả thành công
                        // thêm các trường thông tin của biến document vào danh sách results
                        results.Add(new
                        {
                            documentId = document.DocumentId,
                            fileName = document.FileName,
                            fileType = document.FileType,
                            fileSize = document.FileSize,
                            fileUrl = document.FileUrl,
                            createdAt = document.CreatedAt
                        });
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error uploading file {FileName}", file?.FileName);
                        errors.Add(new
                        {
                            fileName = file?.FileName ?? "Unknown",
                            error = $"Lỗi khi upload file: {ex.Message}"
                        });
                    }
                }

                _logger.LogInformation("Batch upload completed. Success: {SuccessCount}, Failed: {FailedCount}",
                    results.Count, errors.Count);

                return Ok(new
                {
                    success = results.Count, //trả ra số file thành công 
                    failed = errors.Count, // trả về sso file failed
                    total = form.Files.Count, // tổng số file upload
                    documents = results, // danh sách các file đã upload thành công
                    errors = errors // tổng hợp các file bị lỗi
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in batch upload for course {CourseId}", form.CourseId);
                return StatusCode(500, "Lỗi khi upload documents");
            }
        }

        /// <summary>
        /// Update document (chỉ có thể update tên file)
        /// </summary>
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Lecturer")]
        public async Task<ActionResult<DocumentDto>> UpdateDocument(int id, [FromBody] UpdateDocumentDto dto)
        {
            try
            {
                // Kiểm tra quyền
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var isAdmin = User.IsInRole("Admin") || User.IsInRole("Lecturer");

                var document = await _documentService.GetDocumentByIdAsync(id);
                if (document == null)
                {
                    return NotFound("Document không tồn tại");
                }

                // Kiểm tra quyền: chỉ creator hoặc Admin/Lecturer mới có thể update
                if (!isAdmin && (!string.IsNullOrEmpty(userIdClaim) && int.Parse(userIdClaim) != document.CreatedBy))
                {
                    return Forbid("Bạn chỉ có thể cập nhật document mà bạn đã tạo");
                }

                var updatedDocument = await _documentService.UpdateDocumentAsync(id, dto);
                if (updatedDocument == null)
                {
                    return NotFound("Document không tồn tại");
                }

                return Ok(updatedDocument);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating document {DocumentId}", id);
                return StatusCode(500, "Lỗi khi cập nhật document");
            }
        }

        /// <summary>
        /// Delete document
        /// </summary>
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,Lecturer")]
        // truyền id của cái Document cần xóa vào
        public async Task<ActionResult> DeleteDocument(int id)
        {
            try
            {
                // Kiểm tra quyền
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var isAdmin = User.IsInRole("Admin") || User.IsInRole("Lecturer");


                // truyền cái id của document cần xóa vào cái service để lấy ra document đó
                var document = await _documentService.GetDocumentByIdAsync(id);
                if (document == null)
                {
                    return NotFound("Document không tồn tại");
                }

                // Kiểm tra quyền: chỉ creator hoặc Admin/Lecturer mới có thể delete
                if (!isAdmin && (!string.IsNullOrEmpty(userIdClaim) && int.Parse(userIdClaim) != document.CreatedBy))
                {
                    return Forbid("Bạn chỉ có thể xóa document mà bạn đã tạo");
                }

                // Xóa file trên Azure Blob Storage nếu có FilePath (lưu trong PublicId)
                if (!string.IsNullOrEmpty(document.PublicId))
                {
                    try
                    {
                        await _storageService.DeleteFileAsync(document.PublicId);
                        _logger.LogInformation("Deleted file from Azure Blob Storage: {FilePath}", document.PublicId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to delete file from Azure Blob Storage: {FilePath}", document.PublicId);
                        // Tiếp tục xóa record trong DB dù có lỗi khi xóa trên Azure
                    }
                }

                // Xóa record document trong database = cách gọi đến service delete
                var deleted = await _documentService.DeleteDocumentAsync(id);
                if (!deleted)
                {
                    return NotFound("Document không tồn tại");
                }

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting document {DocumentId}", id);
                return StatusCode(500, "Lỗi khi xóa document");
            }
        }

        /// <summary>
        /// Download một document cụ thể theo ID
        /// </summary>
        [HttpGet("{id}/download")]
        [AllowAnonymous]
        public async Task<IActionResult> DownloadDocument(int id)
        {
            try
            {
                var document = await _documentService.GetDocumentByIdAsync(id);
                if (document == null)
                {
                    return NotFound("Tài liệu không tồn tại hoặc đã bị xóa.");
                }

                // Kiểm tra PublicId có tồn tại không (đây là filePath trong Azure)
                if (string.IsNullOrEmpty(document.PublicId))
                {
                    _logger.LogWarning("Document {DocumentId} không có PublicId, không thể download", id);
                    return NotFound("File không tồn tại trên storage.");
                }

                // Download file từ Azure Blob Storage
                var fileStream = await _storageService.DownloadFileAsync(document.PublicId);

                // Xác định content type dựa trên file extension
                var contentType = GetContentType(document.FileName);

                _logger.LogInformation("Downloading document {DocumentId} - {FileName}", id, document.FileName);

                // Trả về file trực tiếp
                return File(fileStream, contentType, document.FileName);
            }
            catch (FileNotFoundException ex)
            {
                _logger.LogWarning(ex, "File not found for document {DocumentId}", id);
                return NotFound("File không tồn tại trên storage.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading document {DocumentId}", id);
                return StatusCode(500, "Lỗi khi tải tài liệu. Vui lòng thử lại sau.");
            }
        }

        /// <summary>
        /// Lấy download URL của document (không tải trực tiếp)
        /// </summary>
        [HttpGet("{id}/download-url")]
        [AllowAnonymous]
        public async Task<IActionResult> GetDownloadUrl(int id)
        {
            try
            {
                var url = await _documentService.GetDownloadUrlAsync(id);
                if (url == null)
                    return NotFound("Tài liệu không tồn tại hoặc đã bị xóa.");

                // KHÔNG redirect trực tiếp, vì URL có thể chứa ký tự Unicode
                return Ok(new { downloadUrl = url });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting download URL for document {DocumentId}", id);
                return StatusCode(500, "Lỗi khi lấy URL tải tài liệu. Vui lòng thử lại sau.");
            }
        }

        /// <summary>
        /// Xác định content type dựa trên file extension
        /// </summary>
        private string GetContentType(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLower();
            return extension switch
            {
                ".pdf" => "application/pdf",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".ppt" => "application/vnd.ms-powerpoint",
                ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
                ".xls" => "application/vnd.ms-excel",
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ".txt" => "text/plain",
                ".rtf" => "application/rtf",
                _ => "application/octet-stream"
            };
        }

        /// <summary>
        /// Download tất cả documents của một course dưới dạng ZIP
        /// </summary>
        [HttpGet("course/{courseId}/download-all")]
        [AllowAnonymous]
        public async Task<IActionResult> DownloadAllDocumentsByCourse(int courseId)
        {
            try
            {
                // Lấy tất cả documents của course
                var documents = await _documentService.GetDocumentsByCourseAsync(courseId);
                var documentList = documents.ToList();

                if (documentList.Count == 0)
                {
                    return NotFound("Không có tài liệu nào trong course này.");
                }

                // Lấy thông tin course để đặt tên file ZIP
                var course = await _uow.Courses.GetByIdAsync(courseId);
                var courseName = course?.Name ?? $"Course_{courseId}";
                var zipFileName = $"{courseName}_Documents_{DateTime.UtcNow.AddHours(7):yyyyMMdd_HHmmss}.zip";

                // Tạo ZIP file trong memory
                using var memoryStream = new MemoryStream();
                using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
                {
                    foreach (var document in documentList)
                    {
                        try
                        {
                            // Kiểm tra PublicId có tồn tại không (đây là filePath trong Azure)
                            if (string.IsNullOrEmpty(document.PublicId))
                            {
                                _logger.LogWarning("Document {DocumentId} không có PublicId, bỏ qua", document.DocumentId);
                                continue;
                            }

                            // Download file từ Azure Blob Storage
                            var fileStream = await _storageService.DownloadFileAsync(document.PublicId);

                            // Tạo entry trong ZIP với tên file gốc
                            var entry = archive.CreateEntry(document.FileName, CompressionLevel.Optimal);
                            using (var entryStream = entry.Open())
                            {
                                await fileStream.CopyToAsync(entryStream);
                            }

                            // Dispose file stream
                            if (fileStream is IDisposable disposable)
                            {
                                disposable.Dispose();
                            }

                            _logger.LogInformation("Added {FileName} to ZIP archive", document.FileName);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error adding document {DocumentId} ({FileName}) to ZIP",
                                document.DocumentId, document.FileName);
                            // Tiếp tục với các file khác nếu một file lỗi
                        }
                    }
                }

                memoryStream.Position = 0;

                _logger.LogInformation("Created ZIP archive for course {CourseId} with {FileCount} files",
                    courseId, documentList.Count);

                return File(memoryStream.ToArray(), "application/zip", zipFileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating ZIP archive for course {CourseId}", courseId);
                return StatusCode(500, "Lỗi khi tạo file ZIP. Vui lòng thử lại sau.");
            }
        }

        /// <summary>
        /// Download nhiều documents được chọn dưới dạng ZIP
        /// </summary>
        //[HttpPost("download-selected")]
        //[AllowAnonymous]
        //public async Task<IActionResult> DownloadSelectedDocuments([FromBody] List<int> documentIds)
        //{
        //    try
        //    {
        //        if (documentIds == null || documentIds.Count == 0)
        //        {
        //            return BadRequest("Vui lòng chọn ít nhất một tài liệu để download.");
        //        }

        //        var documents = new List<DocumentDto>();
        //        foreach (var id in documentIds)
        //        {
        //            var document = await _documentService.GetDocumentByIdAsync(id);
        //            if (document != null)
        //            {
        //                documents.Add(document);
        //            }
        //        }

        //        if (documents.Count == 0)
        //        {
        //            return NotFound("Không tìm thấy tài liệu nào.");
        //        }

        //        // Nhóm documents theo CourseId để xác định có bao nhiêu courses
        //        var documentsByCourse = documents.GroupBy(d => d.CourseId).ToList();
        //        var uniqueCourseIds = documentsByCourse.Select(g => g.Key).ToList();

        //        // Lấy thông tin tất cả courses liên quan
        //        var courses = new Dictionary<int, string>();
        //        foreach (var courseId in uniqueCourseIds)
        //        {
        //            var course = await _uow.Courses.GetByIdAsync(courseId);
        //            courses[courseId] = course?.Name ?? $"Course_{courseId}";
        //        }

        //        // Đặt tên file ZIP dựa trên số lượng courses
        //        string zipFileName;
        //        if (uniqueCourseIds.Count == 1)
        //        {
        //            // Nếu chỉ có 1 course: đặt tên theo course đó
        //            var courseName = courses[uniqueCourseIds.First()];
        //            // Sanitize course name để dùng trong tên file (loại bỏ ký tự đặc biệt)
        //            var sanitizedCourseName = Regex.Replace(courseName, @"[^\w\s-]", "").Trim();
        //            zipFileName = $"{sanitizedCourseName}_SelectedDocuments_{DateTime.UtcNow:yyyyMMdd_HHmmss}.zip";
        //        }
        //        else
        //        {
        //            // Nếu có nhiều courses: đặt tên chung
        //            zipFileName = $"MultipleCourses_SelectedDocuments_{DateTime.UtcNow:yyyyMMdd_HHmmss}.zip";
        //        }

        //        // Tạo ZIP file trong memory
        //        using var memoryStream = new MemoryStream();
        //        using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
        //        {
        //            foreach (var document in documents)
        //            {
        //                try
        //                {
        //                    // Kiểm tra PublicId có tồn tại không
        //                    if (string.IsNullOrEmpty(document.PublicId))
        //                    {
        //                        _logger.LogWarning("Document {DocumentId} không có PublicId, bỏ qua", document.DocumentId);
        //                        continue;
        //                    }

        //                    // Download file từ Azure Blob Storage
        //                    var fileStream = await _storageService.DownloadFileAsync(document.PublicId);

        //                    // Xác định đường dẫn file trong ZIP
        //                    string entryPath;
        //                    if (uniqueCourseIds.Count == 1)
        //                    {
        //                        // Nếu chỉ có 1 course: có thể thêm prefix course name vào tên file hoặc giữ nguyên
        //                        // Ở đây giữ nguyên tên file để đơn giản, nhưng có thể thêm prefix nếu cần
        //                        entryPath = document.FileName;
        //                    }
        //                    else
        //                    {
        //                        // Nếu có nhiều courses: tạo cấu trúc thư mục theo course
        //                        var courseName = courses[document.CourseId];
        //                        // Sanitize course name để dùng trong đường dẫn
        //                        var sanitizedCourseName = Regex.Replace(courseName, @"[^\w\s-]", "").Trim();
        //                        entryPath = $"{sanitizedCourseName}/{document.FileName}";
        //                    }

        //                    // Tạo entry trong ZIP
        //                    var entry = archive.CreateEntry(entryPath, CompressionLevel.Optimal);
        //                    using (var entryStream = entry.Open())
        //                    {
        //                        await fileStream.CopyToAsync(entryStream);
        //                    }

        //                    // Dispose file stream
        //                    if (fileStream is IDisposable disposable)
        //                    {
        //                        disposable.Dispose();
        //                    }

        //                    _logger.LogInformation("Added {FileName} (Course: {CourseName}) to ZIP archive",
        //                        document.FileName, document.CourseName);
        //                }
        //                catch (Exception ex)
        //                {
        //                    _logger.LogError(ex, "Error adding document {DocumentId} ({FileName}) to ZIP",
        //                        document.DocumentId, document.FileName);
        //                    // Tiếp tục với các file khác nếu một file lỗi
        //                }
        //            }
        //        }

        //        memoryStream.Position = 0;

        //        _logger.LogInformation("Created ZIP archive with {FileCount} selected files from {CourseCount} course(s)",
        //            documents.Count, uniqueCourseIds.Count);

        //        return File(memoryStream.ToArray(), "application/zip", zipFileName);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error creating ZIP archive for selected documents");
        //        return StatusCode(500, "Lỗi khi tạo file ZIP. Vui lòng thử lại sau.");
        //    }
        //}


    }
}

