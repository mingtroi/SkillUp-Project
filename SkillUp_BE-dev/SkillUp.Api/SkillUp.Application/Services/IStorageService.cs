namespace SkillUp.Application.Services
{
    /// <summary>
    /// Interface chung cho các dịch vụ lưu trữ file (Azure Blob Storage, Cloudinary, etc.)
    /// </summary>
    public interface IStorageService
    {
        Task<StorageUploadResult> UploadFileAsync(Stream fileStream, string fileName, string folder = "documents");
        Task<bool> DeleteFileAsync(string filePath);
        Task<string> GetFileUrlAsync(string filePath);
        Task<Stream> DownloadFileAsync(string filePath);
    }

    public class StorageUploadResult
    {
        public string Url { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty; // Path trong storage (tương đương PublicId)
        public string Format { get; set; } = string.Empty;
        public long Bytes { get; set; }
    }
}



