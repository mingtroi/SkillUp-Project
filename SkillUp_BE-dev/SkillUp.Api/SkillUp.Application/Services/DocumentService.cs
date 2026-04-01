using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using Azure.Storage;
using Azure;
using Microsoft.EntityFrameworkCore;
using SkillUp.Application.DTOs;
using SkillUp.Application.Interfaces;
using SkillUp.Domain.Entities;
using System.Linq;
using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using Azure.Storage;
using Microsoft.Extensions.Configuration; // Cần cho .Where()

namespace SkillUp.Application.Services
{
    public class DocumentService : IDocumentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly string _connectionString;
        private readonly string _containerName;

        public DocumentService(IUnitOfWork unitOfWork, IConfiguration configuration)
        {
            _unitOfWork = unitOfWork;
            _connectionString = configuration["AzureStorage:ConnectionString"];
            _containerName = configuration["AzureStorage:ContainerName"];
        }

        public async Task<IEnumerable<DocumentDto>> GetDocumentsByCourseAsync(int courseId)
        {
            // Lấy tất cả tài liệu và lọc theo CourseId và IsDeleted
            // sắp xếp theo CreatedAt giảm dần
            var allDocuments = await _unitOfWork.Documents.GetAllAsync();
            var documents = allDocuments
                .Where(d => d.CourseId == courseId && !d.IsDeleted)
                .OrderByDescending(d => d.CreatedAt)
                .ToList();

            // Map từng Document sang DocumentDto
            var result = new List<DocumentDto>();
            foreach (var document in documents)
            {
                var dto = await MapToDocumentDtoAsync(document);
                // Thêm dto vào kết quả
                result.Add(dto);
            }

            return result;
        }

        public async Task<DocumentDto?> GetDocumentByIdAsync(int id)
        {
            var document = await _unitOfWork.Documents.GetByIdAsync(id);
            if (document == null || document.IsDeleted) return null;

            return await MapToDocumentDtoAsync(document);
        }

        public async Task<DocumentDto> CreateDocumentAsync(CreateDocumentDto dto, int createdBy)
        {
            // Kiểm tra course có tồn tại không, bằng cách truyền CourseId vào 
            var course = await _unitOfWork.Courses.GetByIdAsync(dto.CourseId);
            if (course == null || course.IsDeleted)
            {
                throw new InvalidOperationException("Course không tồn tại");
            }

            // Tạo entity Document mới
            var document = new Document
            {
                CourseId = dto.CourseId,
                FileName = dto.FileName,
                FileType = dto.FileType,
                FileSize = dto.FileSize,
                FileUrl = dto.FileUrl,
                PublicId = dto.PublicId, // thực chất ra là FilePath từ Azure
                CreatedBy = createdBy,
                CreatedAt = DateTime.UtcNow.AddHours(7),
                IsDeleted = false
            };

            // Thêm vào database
            await _unitOfWork.Documents.AddAsync(document);
            await _unitOfWork.SaveChangesAsync();

            return await MapToDocumentDtoAsync(document);
        }

        public async Task<DocumentDto?> UpdateDocumentAsync(int id, UpdateDocumentDto dto)
        {
            var document = await _unitOfWork.Documents.GetByIdAsync(id);
            if (document == null || document.IsDeleted) return null;

            if (!string.IsNullOrWhiteSpace(dto.FileName))
            {
                document.FileName = dto.FileName;
            }

            document.UpdatedAt = DateTime.UtcNow.AddHours(7);

            await _unitOfWork.Documents.UpdateAsync(document);
            await _unitOfWork.SaveChangesAsync();

            return await MapToDocumentDtoAsync(document);
        }

        //service xóa document (soft delete)
        public async Task<bool> DeleteDocumentAsync(int id)
        {
            // truyền id vào để tìm document
            var document = await _unitOfWork.Documents.GetByIdAsync(id);
            if (document == null || document.IsDeleted) return false;

            // nếu tìm thấy thì chuyeenr status IsDeleted = true
            document.IsDeleted = true;
            document.UpdatedAt = DateTime.UtcNow.AddHours(7);

            // cập nhật lại database
            await _unitOfWork.Documents.UpdateAsync(document);

            // cuối cung savechanged lại
            await _unitOfWork.SaveChangesAsync();

            return true;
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

        public async Task<string?> GetDownloadUrlAsync(int documentId)
        {
            var document = await _unitOfWork.Documents.GetByIdAsync(documentId);
            if (document == null || document.IsDeleted)
                return null;

            // blobName: dùng đúng tên blob bạn lưu (FileName/PublicId)
            var blobName = document.FileName; // hoặc document.PublicId nếu bạn lưu path như "folder/file.pdf"

            // Khởi tạo thẳng BlobClient từ connection string
            var blobClient = new BlobClient(_connectionString, _containerName, blobName);

            // Nếu BlobClient có shared key (tạo từ connection string), GenerateSasUri sẽ available
            if (!blobClient.CanGenerateSasUri)
            {
                // Trường hợp hiếm khi connection string không có key (Managed Identity),
                // bạn cần dùng DefaultAzureCredential + User Delegation SAS (mình có ví dụ ở dưới).
                throw new InvalidOperationException("Cannot generate SAS from this credential. Check your connection string includes AccountKey.");
            }

            // Tạo SAS đọc (hết hạn sau 1 giờ)
            var expiresOn = DateTimeOffset.UtcNow.AddHours(1);
            var sasUri = blobClient.GenerateSasUri(BlobSasPermissions.Read, expiresOn);

            return sasUri.ToString();
        }

        // Helper: tách AccountKey từ connection string (nếu cần)
        private static string ExtractAccountKeyFromConnectionString(string connectionString)
        {
            var parts = connectionString.Split(';');
            foreach (var part in parts)
            {
                if (part.Trim().StartsWith("AccountKey=", StringComparison.OrdinalIgnoreCase))
                    return part.Split('=')[1];
            }
            throw new InvalidOperationException("AccountKey not found in connection string");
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
    }
}


