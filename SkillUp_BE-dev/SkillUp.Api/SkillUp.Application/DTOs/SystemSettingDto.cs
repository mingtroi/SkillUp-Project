namespace SkillUp.Application.DTOs
{
    /// <summary>
    /// Siêu đơn giản - chỉ có AI API Key
    /// </summary>
    public class AiSettingsResponse
    {
        public string? ApiKey { get; set; } // Masked: "****...abc123"
    }

    /// <summary>
    /// Update AI API Key
    /// </summary>
    public class UpdateAiApiKeyRequest
    {
        public string ApiKey { get; set; } = string.Empty;
    }
}
