using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace SkillUp.Application.Services
{
    public class AzureBlobStorageService : IStorageService
    {
        private readonly BlobServiceClient _blobServiceClient;
        private readonly string _containerName;
        private readonly ILogger<AzureBlobStorageService> _logger;

        public AzureBlobStorageService(IConfiguration configuration, ILogger<AzureBlobStorageService> logger)
        {
            _logger = logger;

            var connectionString = configuration["AzureStorage:ConnectionString"];
            _containerName = configuration["AzureStorage:ContainerName"] ?? "skillup-documents";

            if (string.IsNullOrEmpty(connectionString))
            {
                throw new InvalidOperationException("Azure Storage connection string is missing. Please check appsettings.json");
            }

            _blobServiceClient = new BlobServiceClient(connectionString);

            // Đảm bảo container tồn tại
            InitializeContainerAsync().GetAwaiter().GetResult();
        }

        private async Task InitializeContainerAsync()
        {
            try
            {
                var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
                await containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob);
                _logger.LogInformation("Azure Blob Container '{ContainerName}' is ready", _containerName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error initializing Azure Blob Container");
                throw;
            }
        }

        // hàm dùng để upload File lên trên Azure Blob Storage
        public async Task<StorageUploadResult> UploadFileAsync(Stream fileStream, string fileName, string folder = "documents")
        {
            try
            {
                var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);

                // Tạo unique file name để tránh trùng lặp
                //Tạo tên file unique: Guid.NewGuid() + extension → ví dụ: a1b2c3d4-e5f6-7890-abcd-ef1234567890.pdf
                var extension = Path.GetExtension(fileName);
                var uniqueFileName = $"{Guid.NewGuid()}{extension}";
                // Tạo đường dẫn blob: folder/uniqueFileName → ví dụ: documents/a1b2c3d4-e5f6-7890-abcd-ef1234567890.pdf
                var blobPath = $"{folder}/{uniqueFileName}";

                //upload lên blob
                var blobClient = containerClient.GetBlobClient(blobPath);

                // Upload file
                fileStream.Position = 0;
                await blobClient.UploadAsync(fileStream, overwrite: false);

                // Lấy properties để lấy size
                var properties = await blobClient.GetPropertiesAsync();
                var fileSize = properties.Value.ContentLength;

                // Lấy URL
                var url = blobClient.Uri.ToString();

                _logger.LogInformation("File uploaded successfully to Azure Blob Storage: {BlobPath}, Size: {Size} bytes",
                    blobPath, fileSize);

                return new StorageUploadResult
                {
                    Url = url, // trả về URL để truy cập file
                    FilePath = blobPath, // Lưu path này vào database thay vì PublicId
                    Format = extension.TrimStart('.').ToUpper(),// Lấy định dạng file từ extension
                    Bytes = fileSize
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading file {FileName} to Azure Blob Storage", fileName);
                throw new InvalidOperationException($"Lỗi khi upload file lên Azure Blob Storage: {ex.Message}", ex);
            }
        }

        public async Task<bool> DeleteFileAsync(string filePath)
        {
            try
            {
                var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
                var blobClient = containerClient.GetBlobClient(filePath);

                var result = await blobClient.DeleteIfExistsAsync();

                if (result.Value)
                {
                    _logger.LogInformation("File {FilePath} deleted successfully from Azure Blob Storage", filePath);
                    return true;
                }

                _logger.LogWarning("File {FilePath} not found in Azure Blob Storage", filePath);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting file {FilePath} from Azure Blob Storage", filePath);
                return false;
            }
        }

        public async Task<string> GetFileUrlAsync(string filePath)
        {
            try
            {
                var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
                var blobClient = containerClient.GetBlobClient(filePath);

                // Kiểm tra file có tồn tại không
                var exists = await blobClient.ExistsAsync();
                if (!exists.Value)
                {
                    throw new FileNotFoundException($"File {filePath} not found in Azure Blob Storage");
                }

                return blobClient.Uri.ToString();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting file URL for {FilePath} from Azure Blob Storage", filePath);
                throw;
            }
        }

        public async Task<Stream> DownloadFileAsync(string filePath)
        {
            try
            {
                var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
                var blobClient = containerClient.GetBlobClient(filePath);

                // Kiểm tra file có tồn tại không
                var exists = await blobClient.ExistsAsync();
                if (!exists.Value)
                {
                    throw new FileNotFoundException($"File {filePath} not found in Azure Blob Storage");
                }

                // Download file vào memory stream
                var memoryStream = new MemoryStream();
                await blobClient.DownloadToAsync(memoryStream);
                memoryStream.Position = 0;

                _logger.LogInformation("File {FilePath} downloaded successfully from Azure Blob Storage", filePath);
                return memoryStream;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading file {FilePath} from Azure Blob Storage", filePath);
                throw;
            }
        }
    }
}


