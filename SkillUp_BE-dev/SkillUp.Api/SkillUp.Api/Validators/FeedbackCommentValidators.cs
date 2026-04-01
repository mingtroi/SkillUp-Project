using FluentValidation;
using SkillUp.Application.DTOs;

namespace SkillUp.Api.Validators
{
    public class CreateFeedbackDtoValidator : AbstractValidator<CreateFeedbackDto>
    {
        public CreateFeedbackDtoValidator()
        {
            //RuleFor(x => x.Title)
            //    .NotEmpty().WithMessage("Tiêu đề feedback không được để trống")
            //    .MaximumLength(200).WithMessage("Tiêu đề feedback không được vượt quá 200 ký tự");

            RuleFor(x => x.CourseId)
                .GreaterThan(0).WithMessage("CourseId phải lớn hơn 0");

            RuleFor(x => x.Content)
                .NotEmpty().WithMessage("Nội dung feedback không được để trống")
                .MaximumLength(2000).WithMessage("Nội dung feedback không được vượt quá 2000 ký tự");
        }
    }

    public class UpdateFeedbackDtoValidator : AbstractValidator<UpdateFeedbackDto>
    {
        public UpdateFeedbackDtoValidator()
        {
            RuleFor(x => x.Title)
                .MaximumLength(200).WithMessage("Tiêu đề feedback không được vượt quá 200 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Title));

            RuleFor(x => x.Content)
                .MaximumLength(2000).WithMessage("Nội dung feedback không được vượt quá 2000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Content));
        }
    }

    public class CreateCommentDtoValidator : AbstractValidator<CreateCommentDto>
    {
        public CreateCommentDtoValidator()
        {
            RuleFor(x => x.FeedbackId)
                .GreaterThan(0).WithMessage("FeedbackId phải lớn hơn 0");

            RuleFor(x => x.CommentText)
                .NotEmpty().WithMessage("Nội dung comment không được để trống")
                .MaximumLength(1000).WithMessage("Nội dung comment không được vượt quá 1000 ký tự");
        }
    }

    public class UpdateCommentDtoValidator : AbstractValidator<UpdateCommentDto>
    {
        public UpdateCommentDtoValidator()
        {
            RuleFor(x => x.CommentText)
                .MaximumLength(1000).WithMessage("Nội dung comment không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.CommentText));
        }
    }
}
