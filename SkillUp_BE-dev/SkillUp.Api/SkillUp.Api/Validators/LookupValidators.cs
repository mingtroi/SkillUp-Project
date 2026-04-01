using FluentValidation;
using SkillUp.Application.DTOs;

namespace SkillUp.Api.Validators
{
    public class CreateCourseTypeLookupDtoValidator : AbstractValidator<CreateCourseTypeLookupDto>
    {
        public CreateCourseTypeLookupDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Tên loại khóa học không được để trống")
                .MaximumLength(200).WithMessage("Tên loại khóa học không được vượt quá 200 ký tự");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));

            RuleFor(x => x.DisplayOrder)
                .GreaterThanOrEqualTo(0).WithMessage("Thứ tự hiển thị phải lớn hơn hoặc bằng 0");
        }
    }

    public class UpdateCourseTypeLookupDtoValidator : AbstractValidator<UpdateCourseTypeLookupDto>
    {
        public UpdateCourseTypeLookupDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Tên loại khóa học không được để trống")
                .MaximumLength(200).WithMessage("Tên loại khóa học không được vượt quá 200 ký tự");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));

            RuleFor(x => x.DisplayOrder)
                .GreaterThanOrEqualTo(0).WithMessage("Thứ tự hiển thị phải lớn hơn hoặc bằng 0");
        }
    }

    public class CreateUserLevelLookupDtoValidator : AbstractValidator<CreateUserLevelLookupDto>
    {
        public CreateUserLevelLookupDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Tên cấp độ người dùng không được để trống")
                .MaximumLength(200).WithMessage("Tên cấp độ người dùng không được vượt quá 200 ký tự");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));

            RuleFor(x => x.DisplayOrder)
                .GreaterThanOrEqualTo(0).WithMessage("Thứ tự hiển thị phải lớn hơn hoặc bằng 0");
        }
    }

    public class UpdateUserLevelLookupDtoValidator : AbstractValidator<UpdateUserLevelLookupDto>
    {
        public UpdateUserLevelLookupDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Tên cấp độ người dùng không được để trống")
                .MaximumLength(200).WithMessage("Tên cấp độ người dùng không được vượt quá 200 ký tự");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));

            RuleFor(x => x.DisplayOrder)
                .GreaterThanOrEqualTo(0).WithMessage("Thứ tự hiển thị phải lớn hơn hoặc bằng 0");
        }
    }
}

