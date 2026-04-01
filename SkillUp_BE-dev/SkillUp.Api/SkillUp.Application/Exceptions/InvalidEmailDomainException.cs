namespace SkillUp.Application.Exceptions
{
    public class InvalidEmailDomainException : InvalidOperationException
    {
        public string FieldName { get; }
        public string FieldValue { get; }
        public string RequiredDomain { get; }

        public InvalidEmailDomainException(string message, string fieldName, string fieldValue, string requiredDomain)
            : base(message)
        {
            FieldName = fieldName;
            FieldValue = fieldValue;
            RequiredDomain = requiredDomain;
        }
    }
}

