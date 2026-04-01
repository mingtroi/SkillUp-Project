using FluentValidation;
using SkillUp.Application.DTOs;

namespace SkillUp.Api.Validators
{
    public class CreateRoleDtoValidator : AbstractValidator<CreateRoleDto>
    {
        public CreateRoleDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Tên role không được để trống")
                .MaximumLength(100).WithMessage("Tên role không được vượt quá 100 ký tự")
                .Must(name => !new[] { "Admin", "Manager", "Lecturer", "Employee" }.Contains(name, StringComparer.OrdinalIgnoreCase))
                .WithMessage("Không thể tạo system role (Admin, Manager, Lecturer, Employee)");

            RuleFor(x => x.Description)
                .MaximumLength(500).WithMessage("Mô tả không được vượt quá 500 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));
        }
    }

    public class UpdateRoleDtoValidator : AbstractValidator<UpdateRoleDto>
    {
        public UpdateRoleDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Tên role không được để trống")
                .MaximumLength(100).WithMessage("Tên role không được vượt quá 100 ký tự");

            RuleFor(x => x.Description)
                .MaximumLength(500).WithMessage("Mô tả không được vượt quá 500 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));
        }
    }
}

