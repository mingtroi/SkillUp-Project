using FluentValidation;
using SkillUp.Application.DTOs;

namespace SkillUp.Api.Validators
{
    public class CreateEnrollmentDtoValidator : AbstractValidator<CreateEnrollmentDto>
    {
        public CreateEnrollmentDtoValidator()
        {
            RuleFor(x => x.UserId)
                .GreaterThan(0).WithMessage("UserId phải lớn hơn 0");

            RuleFor(x => x.CourseId)
                .GreaterThan(0).WithMessage("CourseId phải lớn hơn 0");
        }
    }

    public class UpdateEnrollmentDtoValidator : AbstractValidator<UpdateEnrollmentDto>
    {
        public UpdateEnrollmentDtoValidator()
        {
            RuleFor(x => x.ProgressPct)
                .InclusiveBetween(0, 100).WithMessage("Tiến độ phải từ 0 đến 100");

            RuleFor(x => x.Status)
                .Must(s => new[] { "NotStarted", "InProgress", "Completed", "Dropped" }.Contains(s))
                .WithMessage("Status phải là NotStarted, InProgress, Completed hoặc Dropped")
                .When(x => !string.IsNullOrEmpty(x.Status));
        }
    }
}

