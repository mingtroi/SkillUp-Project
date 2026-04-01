namespace SkillUp.Application.Exceptions
{
    /// <summary>
    /// Exception thrown when attempting to create a duplicate resource
    /// </summary>
    public class DuplicateException : InvalidOperationException
    {
        public string ResourceType { get; }
        public string? FieldName { get; }
        public object? FieldValue { get; }

        public DuplicateException(string message) : base(message)
        {
            ResourceType = string.Empty;
        }

        public DuplicateException(string message, string resourceType, string? fieldName = null, object? fieldValue = null)
            : base(message)
        {
            ResourceType = resourceType;
            FieldName = fieldName;
            FieldValue = fieldValue;
        }
    }
}

