using FluentValidation;
using SkillUp.Application.DTOs;

namespace SkillUp.Api.Validators
{
    public class ActivateUserRequestValidator : AbstractValidator<ActivateUserRequest>
    {
        public ActivateUserRequestValidator()
        {
            RuleFor(x => x.Active).NotNull();
        }
    }

    public class UpdateUserLevelRequestValidator : AbstractValidator<UpdateUserLevelRequest>
    {
        public UpdateUserLevelRequestValidator()
        {
            RuleFor(x => x.LevelId)
                .Must(id => !id.HasValue || id.Value >= 0)
                .WithMessage("LevelId phải lớn hơn hoặc bằng 0");
        }
    }
}

