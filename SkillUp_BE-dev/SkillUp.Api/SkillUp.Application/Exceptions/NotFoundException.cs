namespace SkillUp.Application.Exceptions
{
    /// <summary>
    /// Exception thrown when a requested resource is not found
    /// </summary>
    public class NotFoundException : InvalidOperationException
    {
        public string ResourceType { get; }
        public object? ResourceId { get; }

        public NotFoundException(string message) : base(message)
        {
            ResourceType = string.Empty;
        }

        public NotFoundException(string message, string resourceType, object? resourceId = null)
            : base(message)
        {
            ResourceType = resourceType;
            ResourceId = resourceId;
        }
    }
}

