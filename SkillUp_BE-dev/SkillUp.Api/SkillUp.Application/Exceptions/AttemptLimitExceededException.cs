namespace SkillUp.Application.Exceptions
{
    /// <summary>
    /// Exception thrown when attempt limit is exceeded (e.g., quiz attempts)
    /// </summary>
    public class AttemptLimitExceededException : InvalidOperationException
    {
        public int AttemptLimit { get; }
        public int CurrentAttempts { get; }

        public AttemptLimitExceededException(string message, int attemptLimit, int currentAttempts)
            : base(message)
        {
            AttemptLimit = attemptLimit;
            CurrentAttempts = currentAttempts;
        }
    }
}

