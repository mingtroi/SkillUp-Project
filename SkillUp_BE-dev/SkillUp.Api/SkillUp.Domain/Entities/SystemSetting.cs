using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SkillUp.Domain.Entities
{
    /// <summary>
    /// System settings for configurable values (API keys, limits, etc.)
    /// Admin can update these via UI instead of editing appsettings.json
    /// </summary>
    [Table("SystemSettings")]
    public class SystemSetting
    {
        [Key]
        [MaxLength(100)]
        public string Key { get; set; } = string.Empty;

        [Required]
        public string Value { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        /// <summary>
        /// Category for grouping settings (AI, Email, Storage, etc.)
        /// </summary>
        [MaxLength(50)]
        public string Category { get; set; } = "General";

        /// <summary>
        /// Is this setting sensitive? (e.g., API keys, passwords)
        /// If true, UI should mask the value
        /// </summary>
        public bool IsSecure { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// User who last updated this setting
        /// </summary>
        public int? UpdatedBy { get; set; }

        [ForeignKey("UpdatedBy")]
        public User? UpdatedByUser { get; set; }
    }

    /// <summary>
    /// Predefined setting keys (constants)
    /// </summary>
    public static class SystemSettingKeys
    {
        // AI Settings
        public const string AI_API_KEY = "AI_API_KEY";
        public const string AI_MODEL = "AI_MODEL";
        public const string AI_MAX_TOKENS = "AI_MAX_TOKENS";
        public const string AI_TEMPERATURE = "AI_TEMPERATURE";

        // Email Settings (SendGrid)
        public const string EMAIL_API_KEY = "EMAIL_API_KEY";
        public const string EMAIL_FROM_ADDRESS = "EMAIL_FROM_ADDRESS";
        public const string EMAIL_FROM_NAME = "EMAIL_FROM_NAME";

        // Storage Settings (Azure Blob / Cloudinary)
        public const string STORAGE_TYPE = "STORAGE_TYPE"; // "AzureBlob" or "Cloudinary"
        public const string AZURE_BLOB_CONNECTION = "AZURE_BLOB_CONNECTION";
        public const string CLOUDINARY_CLOUD_NAME = "CLOUDINARY_CLOUD_NAME";
        public const string CLOUDINARY_API_KEY = "CLOUDINARY_API_KEY";
        public const string CLOUDINARY_API_SECRET = "CLOUDINARY_API_SECRET";
    }
}
