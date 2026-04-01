using CloudinaryDotNet.Actions;

namespace SkillUp.Application.Services
{
    public interface ICloudinaryService
    {
        Task<CloudinaryUploadResult> UploadFileAsync(Stream fileStream, string fileName, string folder = "lessons");
        Task<bool> DeleteFileAsync(string publicId, ResourceType? resourceType = null);
        Task<CloudinaryFileInfo?> GetFileInfoAsync(string publicId);
    }

    public class CloudinaryUploadResult
    {
        public string Url { get; set; } = string.Empty;
        public string PublicId { get; set; } = string.Empty;
        public string Format { get; set; } = string.Empty;
        public long Bytes { get; set; }
        public double? Duration { get; set; } // Thời lượng video (giây) - chỉ có khi upload video
        public int? Width { get; set; } // Chiều rộng video/image
        public int? Height { get; set; } // Chiều cao video/image
    }

    public class CloudinaryFileInfo
    {
        public string PublicId { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string Format { get; set; } = string.Empty;
        public long Bytes { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public DateTime CreatedAt { get; set; }
        public string ResourceType { get; set; } = string.Empty;
    }
}


