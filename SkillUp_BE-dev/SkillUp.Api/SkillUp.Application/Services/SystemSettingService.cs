using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SkillUp.Application.DTOs;
using SkillUp.Application.Interfaces;
using SkillUp.Domain.Entities;

namespace SkillUp.Application.Services
{
    public class SystemSettingService : ISystemSettingService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMemoryCache _cache;
        private const string CACHE_KEY = "AI_API_KEY";
        private const int CACHE_MINUTES = 60;

        public SystemSettingService(IUnitOfWork unitOfWork, IMemoryCache cache)
        {
            _unitOfWork = unitOfWork;
            _cache = cache;
        }

        public async Task<AiSettingsResponse> GetAiApiKeyAsync()
        {
            var apiKey = await GetAiApiKeyValueAsync();
            return new AiSettingsResponse
            {
                ApiKey = MaskValue(apiKey)
            };
        }

        public async Task<AiSettingsResponse> UpdateAiApiKeyAsync(UpdateAiApiKeyRequest request, int updatedByUserId)
        {
            var setting = await _unitOfWork.SystemSettings
                .GetQueryable()
                .FirstOrDefaultAsync(s => s.Key == SystemSettingKeys.AI_API_KEY);

            if (setting == null)
            {
                // Create new
                setting = new SystemSetting
                {
                    Key = SystemSettingKeys.AI_API_KEY,
                    Value = request.ApiKey,
                    Description = "Google Gemini API Key",
                    Category = "AI",
                    IsSecure = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedBy = updatedByUserId
                };
                await _unitOfWork.SystemSettings.AddAsync(setting);
            }
            else
            {
                // Update existing
                setting.Value = request.ApiKey;
                setting.UpdatedAt = DateTime.UtcNow;
                setting.UpdatedBy = updatedByUserId;
                await _unitOfWork.SystemSettings.UpdateAsync(setting);
            }

            await _unitOfWork.SaveChangesAsync();

            // Invalidate cache
            _cache.Remove(CACHE_KEY);

            return new AiSettingsResponse
            {
                ApiKey = MaskValue(request.ApiKey)
            };
        }

        public async Task<string?> GetAiApiKeyValueAsync()
        {
            // Try cache first
            if (_cache.TryGetValue<string>(CACHE_KEY, out var cachedValue))
            {
                return cachedValue;
            }

            // Fetch from database
            var setting = await _unitOfWork.SystemSettings
                .GetQueryable()
                .FirstOrDefaultAsync(s => s.Key == SystemSettingKeys.AI_API_KEY);

            if (setting == null)
                return null;

            // Cache the value
            _cache.Set(CACHE_KEY, setting.Value, TimeSpan.FromMinutes(CACHE_MINUTES));

            return setting.Value;
        }

        /// <summary>
        /// Get any setting value by key (no caching for generic settings)
        /// </summary>
        public async Task<string?> GetSettingValueAsync(string key)
        {
            var setting = await _unitOfWork.SystemSettings
                .GetQueryable()
                .FirstOrDefaultAsync(s => s.Key == key);

            return setting?.Value;
        }

        // Helper: Mask sensitive values
        private string? MaskValue(string? value)
        {
            if (string.IsNullOrEmpty(value))
                return null;

            if (value.Length > 6)
            {
                return "****..." + value.Substring(value.Length - 6);
            }
            return "****";
        }
    }
}
