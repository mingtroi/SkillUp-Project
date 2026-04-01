using System.Collections.Generic;

namespace SkillUp.Domain.Constants
{
    public static class CourseStatuses
    {
        public const string Draft = "Draft";
        public const string Pending = "Pending";
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";

        public static readonly IReadOnlyCollection<string> All = new[]
        {
            Draft,
            Pending,
            Approved,
            Rejected
        };
    }
}


