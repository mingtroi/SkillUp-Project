using FluentValidation;
using SkillUp.Application.DTOs;

namespace SkillUp.Api.Validators
{
    public class CreateDocumentDtoValidator : AbstractValidator<CreateDocumentDto>
    {
        public CreateDocumentDtoValidator()
        {
            RuleFor(x => x.CourseId)
                .GreaterThan(0).WithMessage("CourseId phải lớn hơn 0");

            RuleFor(x => x.FileName)
                .NotEmpty().WithMessage("Tên file không được để trống")
                .MaximumLength(500).WithMessage("Tên file không được vượt quá 500 ký tự");

            RuleFor(x => x.FileType)
                .NotEmpty().WithMessage("Loại file không được để trống")
                .MaximumLength(50).WithMessage("Loại file không được vượt quá 50 ký tự");

            RuleFor(x => x.FileSize)
                .GreaterThan(0).WithMessage("Kích thước file phải lớn hơn 0")
                .LessThanOrEqualTo(100_000_000).WithMessage("Kích thước file không được vượt quá 100MB");

            RuleFor(x => x.FileUrl)
                .NotEmpty().WithMessage("FileUrl không được để trống")
                .MaximumLength(1000).WithMessage("FileUrl không được vượt quá 1000 ký tự");
        }
    }

    public class UpdateDocumentDtoValidator : AbstractValidator<UpdateDocumentDto>
    {
        public UpdateDocumentDtoValidator()
        {
            RuleFor(x => x.FileName)
                .MaximumLength(500).WithMessage("Tên file không được vượt quá 500 ký tự")
                .When(x => !string.IsNullOrEmpty(x.FileName));
        }
    }
}

