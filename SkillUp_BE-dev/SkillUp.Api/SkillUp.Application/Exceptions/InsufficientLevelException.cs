namespace SkillUp.Application.Exceptions
{
    /// <summary>
    /// Exception thrown when user's level is insufficient to enroll in a learning path or course
    /// </summary>
    public class InsufficientLevelException : InvalidOperationException
    {
        public string UserLevel { get; }
        public string RequiredLevel { get; }

        public InsufficientLevelException(string message, string userLevel, string requiredLevel)
            : base(message)
        {
            UserLevel = userLevel;
            RequiredLevel = requiredLevel;
        }
    }
}

