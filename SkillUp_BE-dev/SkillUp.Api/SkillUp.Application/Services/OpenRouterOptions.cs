namespace SkillUp.Application.Services
{
    /// <summary>
    /// Configuration options for OpenRouter AI service
    /// OpenRouter is a proxy service that provides access to multiple AI models (GPT-4, Claude, Gemini, etc.)
    /// Free tier: $5 credit on signup + free models available
    /// </summary>
    public class OpenRouterOptions
    {
        /// <summary>
        /// OpenRouter API Key
        /// Get it from: https://openrouter.ai/keys
        /// </summary>
        public string ApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Model name (default: free Gemini via OpenRouter)
        /// Free models: google/gemini-2.0-flash-exp:free, meta-llama/llama-3.1-8b-instruct:free
        /// Paid models: openai/gpt-4, anthropic/claude-3-opus
        /// </summary>
        public string ModelName { get; set; } = "mistralai/mistral-7b-instruct:free";

        /// <summary>
        /// Temperature for response creativity (0.0 - 1.0, default: 0.7)
        /// </summary>
        public double Temperature { get; set; } = 0.7;

        /// <summary>
        /// Maximum tokens in response (default: 2048)
        /// </summary>
        public int MaxTokens { get; set; } = 2048;
    }
}

