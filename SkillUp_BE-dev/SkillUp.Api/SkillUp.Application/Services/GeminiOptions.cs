namespace SkillUp.Application.Services
{
    /// <summary>
    /// Configuration options for Google Gemini AI service
    /// </summary>
    public class GeminiOptions
    {
        /// <summary>
        /// Gemini API Key from Google AI Studio
        /// Get it from: https://aistudio.google.com/app/apikey
        /// </summary>
        public string ApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Gemini model name (default: gemini-2.0-flash)
        /// Valid models (Dec 2025): gemini-2.0-flash, gemini-2.0-flash-exp, gemini-1.5-pro, gemini-1.5-flash
        /// </summary>
        public string ModelName { get; set; } = "gemini-2.0-flash";

        /// <summary>
        /// Maximum tokens in response (default: 2048)
        /// </summary>
        public int MaxOutputTokens { get; set; } = 2048;

        /// <summary>
        /// Temperature for response creativity (0.0 - 1.0, default: 0.7)
        /// Lower = more focused, Higher = more creative
        /// </summary>
        public double Temperature { get; set; } = 0.7;
    }
}

