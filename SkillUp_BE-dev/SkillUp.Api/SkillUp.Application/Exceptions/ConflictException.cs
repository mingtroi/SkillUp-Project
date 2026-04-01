namespace SkillUp.Application.Exceptions
{
    /// <summary>
    /// Exception thrown when there's a conflict (e.g., order index conflict)
    /// </summary>
    public class ConflictException : InvalidOperationException
    {
        public string ConflictType { get; }
        public object? ConflictValue { get; }

        public ConflictException(string message) : base(message)
        {
            ConflictType = string.Empty;
        }

        public ConflictException(string message, string conflictType, object? conflictValue = null)
            : base(message)
        {
            ConflictType = conflictType;
            ConflictValue = conflictValue;
        }
    }
}

