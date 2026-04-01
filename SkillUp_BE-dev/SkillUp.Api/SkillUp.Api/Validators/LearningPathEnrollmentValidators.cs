using FluentValidation;
using SkillUp.Application.DTOs;

namespace SkillUp.Api.Validators
{
    public class CreateLearningPathEnrollmentDtoValidator : AbstractValidator<CreateLearningPathEnrollmentDto>
    {
        public CreateLearningPathEnrollmentDtoValidator()
        {
            // UserId có thể = 0 (sẽ được set từ JWT token trong controller)
            // Cho phép >= 0 để không block khi frontend gửi UserId = 0
            RuleFor(x => x.UserId)
                .GreaterThanOrEqualTo(0).WithMessage("UserId phải lớn hơn hoặc bằng 0");

            RuleFor(x => x.LearningPathId)
                .GreaterThan(0).WithMessage("LearningPathId phải lớn hơn 0");
        }
    }

    public class UpdateLearningPathEnrollmentDtoValidator : AbstractValidator<UpdateLearningPathEnrollmentDto>
    {
        public UpdateLearningPathEnrollmentDtoValidator()
        {
            RuleFor(x => x.ProgressPct)
                .InclusiveBetween(0, 100).WithMessage("Tiến độ phải từ 0 đến 100")
                .When(x => x.ProgressPct.HasValue);

            RuleFor(x => x.Status)
                .Must(s => new[] { "NotStarted", "InProgress", "Completed", "Dropped" }.Contains(s))
                .WithMessage("Status phải là NotStarted, InProgress, Completed hoặc Dropped")
                .When(x => !string.IsNullOrEmpty(x.Status));
        }
    }
}

