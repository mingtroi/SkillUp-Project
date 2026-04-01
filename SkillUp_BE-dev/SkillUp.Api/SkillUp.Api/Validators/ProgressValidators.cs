using FluentValidation;
using SkillUp.Application.DTOs;

namespace SkillUp.Api.Validators
{
    public class UpdateCourseProgressRequestValidator : AbstractValidator<UpdateCourseProgressRequest>
    {
        public UpdateCourseProgressRequestValidator()
        {
            RuleFor(x => x.ProgressPct)
                .GreaterThanOrEqualTo(0)
                .LessThanOrEqualTo(100);

            RuleFor(x => x.Status)
                .Must(s => s == null || new[] { "NotStarted", "InProgress", "Completed" }.Contains(s))
                .WithMessage("Status must be NotStarted, InProgress, or Completed");
        }
    }

    public class UpdateSubLessonProgressRequestValidator : AbstractValidator<UpdateSubLessonProgressRequest>
    {
        public UpdateSubLessonProgressRequestValidator()
        {
            RuleFor(x => x)
                .NotNull();
        }
    }
}


