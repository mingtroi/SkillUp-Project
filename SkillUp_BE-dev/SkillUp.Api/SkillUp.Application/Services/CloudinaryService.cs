using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace SkillUp.Application.Services
{
    //service được dùng để tương tác với Cloudinary API
    public class CloudinaryService : ICloudinaryService
    {
        private readonly Cloudinary _cloudinary;
        private readonly ILogger<CloudinaryService> _logger;

        public CloudinaryService(IConfiguration configuration, ILogger<CloudinaryService> logger)
        {
            _logger = logger;
            
            var cloudName = configuration["Cloudinary:CloudName"];
            var apiKey = configuration["Cloudinary:ApiKey"];
            var apiSecret = configuration["Cloudinary:ApiSecret"];

            if (string.IsNullOrEmpty(cloudName) || string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(apiSecret))
            {
                throw new InvalidOperationException("Cloudinary configuration is missing. Please check appsettings.json");
            }

            var account = new Account(cloudName, apiKey, apiSecret);
            _cloudinary = new Cloudinary(account);
        }

        // được dùng để upload file lên Cloudinary( dùng cho ảnh và cả video)
        public async Task<CloudinaryUploadResult> UploadFileAsync(Stream fileStream, string fileName, string folder = "lessons")
        {
            try
            {
                // Xác định resource type dựa trên extension
                var extension = Path.GetExtension(fileName).ToLower();
                // neu la anh
                if (new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" }.Contains(extension))
                {
                    // tạo ImageUploadParams để upload ảnh
                    var imageUploadParams = new ImageUploadParams
                    {
                        File = new FileDescription(fileName, fileStream),
                        Folder = folder,
                        UseFilename = true,
                        UniqueFilename = true,
                        Overwrite = false
                    };
                    // gọi dến hàm UploadAsync của cloudinary để upload ảnh( đây là api riêng biệt của cloudinary)
                    var imageResult = await _cloudinary.UploadAsync(imageUploadParams);

                    // trả về kết quả upload
                    return new CloudinaryUploadResult
                    {
                        Url = imageResult.Url?.ToString() ?? string.Empty,
                        PublicId = imageResult.PublicId,
                        Format = imageResult.Format ?? string.Empty,
                        Bytes = imageResult.Bytes,
                        Duration = null, // Image không có duration
                        Width = imageResult.Width,
                        Height = imageResult.Height
                    };
                }
                // nếu là video thì cũng tương tự ảnh nhưng có thêm trường duration
                else if (new[] { ".mp4", ".avi", ".mov", ".wmv", ".flv", ".webm" }.Contains(extension))
                {
                    var videoUploadParams = new VideoUploadParams
                    {
                        File = new FileDescription(fileName, fileStream),
                        Folder = folder,
                        UseFilename = true,
                        UniqueFilename = true,
                        Overwrite = false
                    };
                    var videoResult = await _cloudinary.UploadAsync(videoUploadParams);
                    
                    return new CloudinaryUploadResult
                    {
                        Url = videoResult.Url?.ToString() ?? string.Empty,
                        PublicId = videoResult.PublicId,
                        Format = videoResult.Format ?? string.Empty,
                        Bytes = videoResult.Bytes,
                        Duration = videoResult.Duration, // Thời lượng video (giây) - Cloudinary tự động phân tích
                        Width = videoResult.Width,
                        Height = videoResult.Height
                    };
                }
                else
                {
                    // Raw files (PDF, DOC, etc.)
                    var rawUploadParams = new RawUploadParams
                    {
                        File = new FileDescription(fileName, fileStream),
                        Folder = folder,
                        UseFilename = true,
                        UniqueFilename = true,
                        Overwrite = false
                    };
                    var rawResult = await _cloudinary.UploadAsync(rawUploadParams);
                    
                    return new CloudinaryUploadResult
                    {
                        Url = rawResult.Url?.ToString() ?? string.Empty,
                        PublicId = rawResult.PublicId,
                        Format = rawResult.Format ?? string.Empty,
                        Bytes = rawResult.Bytes,
                        Duration = null, // Raw files không có duration
                        Width = null,
                        Height = null
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading file {FileName} to Cloudinary", fileName);
                throw new InvalidOperationException($"Lỗi khi upload file lên Cloudinary: {ex.Message}", ex);
            }
        }

        // hàm được sử dụng để xóa file khỏi Cloudinary
        public async Task<bool> DeleteFileAsync(string publicId, ResourceType? resourceType = null)
        {
            try
            {
                // Tạo DeletionParams với publicId
                // Nếu không có resourceType, Cloudinary sẽ tự động detect
                // Nhưng với video, nên chỉ định rõ để tránh nhầm lẫn
                var deleteParams = new DeletionParams(publicId);
                
                // Nếu có chỉ định resourceType, set vào deleteParams
                // Mặc định Cloudinary sẽ tự động detect, nhưng với video cần chỉ định rõ
                if (resourceType.HasValue)
                {
                    // Chỉ định rõ resource type nếu được cung cấp
                    deleteParams.ResourceType = resourceType.Value;
                }
                // Gọi API DestroyAsync của cloudinary để mà xóa
                //
                var result = await _cloudinary.DestroyAsync(deleteParams);
                

                if (result.Result == "ok")
                {
                    _logger.LogInformation("File {PublicId} (ResourceType: {ResourceType}) deleted successfully from Cloudinary", 
                        publicId, resourceType?.ToString() ?? "auto");
                    return true;
                }
                
                _logger.LogWarning("Failed to delete file {PublicId} (ResourceType: {ResourceType}) from Cloudinary. Result: {Result}", 
                    publicId, resourceType?.ToString() ?? "auto", result.Result);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting file {PublicId} (ResourceType: {ResourceType}) from Cloudinary", 
                    publicId, resourceType?.ToString() ?? "auto");
                return false;
            }
        }

        public Task<CloudinaryFileInfo?> GetFileInfoAsync(string publicId)
        {
            throw new NotImplementedException();
        }
    }
}

