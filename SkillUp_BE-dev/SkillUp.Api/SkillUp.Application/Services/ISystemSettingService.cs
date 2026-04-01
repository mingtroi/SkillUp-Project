using SkillUp.Application.DTOs;

namespace SkillUp.Application.Services
{
    public interface ISystemSettingService
    {
        /// <summary>
        /// Get AI API Key (masked)
        /// </summary>
        Task<AiSettingsResponse> GetAiApiKeyAsync();

        /// <summary>
        /// Update AI API Key
        /// </summary>
        Task<AiSettingsResponse> UpdateAiApiKeyAsync(UpdateAiApiKeyRequest request, int updatedByUserId);

        /// <summary>
        /// Get raw AI API Key value (not masked) - for internal AI service use
        /// </summary>
        Task<string?> GetAiApiKeyValueAsync();

        /// <summary>
        /// Get any setting value by key (generic method for internal use)
        /// </summary>
        Task<string?> GetSettingValueAsync(string key);
    }
}
