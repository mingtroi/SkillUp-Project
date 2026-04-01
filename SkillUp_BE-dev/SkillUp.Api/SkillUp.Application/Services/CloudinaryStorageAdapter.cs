using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace SkillUp.Application.Services
{
    /// <summary>
    /// Adapter để sử dụng Cloudinary như một IStorageService
    /// Cho phép chuyển đổi dễ dàng giữa Azure Blob Storage và Cloudinary
    /// </summary>
    public class CloudinaryStorageAdapter : IStorageService
    {
        private readonly ICloudinaryService _cloudinaryService;
        private readonly ILogger<CloudinaryStorageAdapter> _logger;

        public CloudinaryStorageAdapter(ICloudinaryService cloudinaryService, ILogger<CloudinaryStorageAdapter> logger)
        {
            _cloudinaryService = cloudinaryService;
            _logger = logger;
        }

        public async Task<StorageUploadResult> UploadFileAsync(Stream fileStream, string fileName, string folder = "documents")
        {
            var result = await _cloudinaryService.UploadFileAsync(fileStream, fileName, folder);
            
            return new StorageUploadResult
            {
                Url = result.Url,
                FilePath = result.PublicId, // PublicId từ Cloudinary
                Format = result.Format,
                Bytes = result.Bytes
            };
        }

        public async Task<bool> DeleteFileAsync(string filePath)
        {
            // filePath ở đây là PublicId từ Cloudinary
            return await _cloudinaryService.DeleteFileAsync(filePath);
        }

        public async Task<string> GetFileUrlAsync(string filePath)
        {
            // Với Cloudinary, có thể tạo URL từ PublicId
            // Hoặc lấy từ database nếu đã lưu URL
            // Tạm thời throw exception vì cần thêm logic
            throw new NotImplementedException("GetFileUrlAsync chưa được implement cho Cloudinary adapter. Sử dụng URL đã lưu trong database.");
        }
        public async Task<Stream> DownloadFileAsync(string filePath)
        {
            // Với Cloudinary, cần download từ URL
            // Tạm thời throw exception vì cần URL từ database
            throw new NotImplementedException("DownloadFileAsync chưa được implement cho Cloudinary adapter. Sử dụng Azure Blob Storage cho tính năng download ZIP.");
        }
    }
}


