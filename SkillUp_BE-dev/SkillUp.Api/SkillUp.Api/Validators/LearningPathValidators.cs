using FluentValidation;
using SkillUp.Application.DTOs;

namespace SkillUp.Api.Validators
{
    public class CreateLearningPathDtoValidator : AbstractValidator<CreateLearningPathDto>
    {
        public CreateLearningPathDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Tên lộ trình học tập không được để trống")
                .MaximumLength(200).WithMessage("Tên lộ trình học tập không được vượt quá 200 ký tự");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));

            RuleFor(x => x.LevelId)
                .GreaterThan(0).WithMessage("LevelId phải lớn hơn 0");
            // Duration: Tự động tính từ courses, không validate
        }
    }

    public class UpdateLearningPathDtoValidator : AbstractValidator<UpdateLearningPathDto>
    {
        public UpdateLearningPathDtoValidator()
        {
            RuleFor(x => x.Name)
                .MaximumLength(200).WithMessage("Tên lộ trình học tập không được vượt quá 200 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Name));

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));

            RuleFor(x => x.LevelId)
                .GreaterThan(0).WithMessage("LevelId phải lớn hơn 0")
                .When(x => x.LevelId.HasValue);
            // Duration: Tự động tính từ courses, không validate
        }
    }

    public class CreateLearningPathItemDtoValidator : AbstractValidator<CreateLearningPathItemDto>
    {
        public CreateLearningPathItemDtoValidator()
        {
            RuleFor(x => x.CourseId)
                .GreaterThan(0).WithMessage("ID khóa học phải lớn hơn 0");

            // OrderIndex có thể = 0 (sẽ tự động tính trong service)
            RuleFor(x => x.OrderIndex)
                .GreaterThanOrEqualTo(0).WithMessage("Thứ tự phải lớn hơn hoặc bằng 0");

            RuleFor(x => x.Description)
                .MaximumLength(500).WithMessage("Mô tả không được vượt quá 500 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));
        }
    }

    public class UpdateLearningPathItemDtoValidator : AbstractValidator<UpdateLearningPathItemDto>
    {
        public UpdateLearningPathItemDtoValidator()
        {
            RuleFor(x => x.OrderIndex)
                .GreaterThanOrEqualTo(1).WithMessage("Thứ tự phải lớn hơn hoặc bằng 1")
                .When(x => x.OrderIndex.HasValue);

            RuleFor(x => x.Description)
                .MaximumLength(500).WithMessage("Mô tả không được vượt quá 500 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));
        }
    }

    public class ReorderLearningPathItemDtoValidator : AbstractValidator<ReorderLearningPathItemDto>
    {
        public ReorderLearningPathItemDtoValidator()
        {
            // Cho phép OrderIndex >= 0, validation chi tiết sẽ được kiểm tra trong service
            RuleFor(x => x.OrderIndex)
                .GreaterThanOrEqualTo(0).WithMessage("Thứ tự phải lớn hơn hoặc bằng 0");
        }
    }

    public class UpdateLearningPathStatusDtoValidator : AbstractValidator<UpdateLearningPathStatusDto>
    {
        public UpdateLearningPathStatusDtoValidator()
        {
            RuleFor(x => x.Status)
                .NotEmpty().WithMessage("Status không được để trống")
                .Must(s => new[] { "Active", "Inactive" }.Contains(s))
                .WithMessage("Status phải là Active hoặc Inactive");
        }
    }
}
