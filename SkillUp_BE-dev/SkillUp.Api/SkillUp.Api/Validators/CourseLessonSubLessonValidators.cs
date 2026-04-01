using FluentValidation;
using SkillUp.Application.DTOs;

namespace SkillUp.Api.Validators
{
    public class CreateCourseDtoValidator : AbstractValidator<CreateCourseDto>
    {
        public CreateCourseDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Tên khóa học không được để trống")
                .MaximumLength(200).WithMessage("Tên khóa học không được vượt quá 200 ký tự");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));

            RuleFor(x => x.CourseTypeId)
                .GreaterThan(0).WithMessage("CourseTypeId phải lớn hơn 0")
                .When(x => x.CourseTypeId.HasValue);

            RuleFor(x => x.TargetLevelId)
                .GreaterThan(0).WithMessage("TargetLevelId phải lớn hơn 0")
                .When(x => x.TargetLevelId.HasValue);

            RuleFor(x => x.Duration)
                .GreaterThan(0).WithMessage("Thời lượng khóa học phải lớn hơn 0")
                .When(x => x.Duration.HasValue);

            RuleFor(x => x.CreatedBy)
                .GreaterThan(0).WithMessage("CreatedBy phải lớn hơn 0");
        }
    }

    public class CreateCourseFormDtoValidator : AbstractValidator<CreateCourseFormDto>
    {
        public CreateCourseFormDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Tên khóa học không được để trống")
                .MaximumLength(200).WithMessage("Tên khóa học không được vượt quá 200 ký tự");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));

            RuleFor(x => x.CourseTypeId)
                .GreaterThan(0).WithMessage("CourseTypeId phải lớn hơn 0")
                .When(x => x.CourseTypeId.HasValue);

            RuleFor(x => x.TargetLevelId)
                .GreaterThan(0).WithMessage("TargetLevelId phải lớn hơn 0")
                .When(x => x.TargetLevelId.HasValue);

            RuleFor(x => x.Duration)
                .GreaterThan(0).WithMessage("Thời lượng khóa học phải lớn hơn 0")
                .When(x => x.Duration.HasValue);
        }
    }

    public class UpdateCourseDtoValidator : AbstractValidator<UpdateCourseDto>
    {
        public UpdateCourseDtoValidator()
        {
            RuleFor(x => x.Name)
                .MaximumLength(200).WithMessage("Tên khóa học không được vượt quá 200 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Name));

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));

            RuleFor(x => x.RejectionReason)
                .MaximumLength(1000).WithMessage("Lý do từ chối không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.RejectionReason));

            RuleFor(x => x.CourseTypeId)
                .GreaterThan(0).WithMessage("CourseTypeId phải lớn hơn 0")
                .When(x => x.CourseTypeId.HasValue);

            RuleFor(x => x.TargetLevelId)
                .GreaterThan(0).WithMessage("TargetLevelId phải lớn hơn 0")
                .When(x => x.TargetLevelId.HasValue);

            RuleFor(x => x.Duration)
                .GreaterThan(0).WithMessage("Thời lượng khóa học phải lớn hơn 0")
                .When(x => x.Duration.HasValue);
        }
    }

    public class UpdateCourseFormDtoValidator : AbstractValidator<UpdateCourseFormDto>
    {
        public UpdateCourseFormDtoValidator()
        {
            RuleFor(x => x.name)
                .MaximumLength(200).WithMessage("Tên khóa học không được vượt quá 200 ký tự")
                .When(x => !string.IsNullOrEmpty(x.name));

            RuleFor(x => x.description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.description));

            RuleFor(x => x.courseTypeId)
                .GreaterThan(0).WithMessage("CourseTypeId phải lớn hơn 0")
                .When(x => x.courseTypeId.HasValue);

            RuleFor(x => x.targetLevelId)
                .GreaterThan(0).WithMessage("TargetLevelId phải lớn hơn 0")
                .When(x => x.targetLevelId.HasValue);

            RuleFor(x => x.duration)
                .GreaterThan(0).WithMessage("Thời lượng khóa học phải lớn hơn 0")
                .When(x => x.duration.HasValue);
        }
    }

    public class CreateLessonDtoValidator : AbstractValidator<CreateLessonDto>
    {
        public CreateLessonDtoValidator()
        {
            RuleFor(x => x.CourseId)
                .GreaterThan(0).WithMessage("CourseId phải lớn hơn 0");

            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Tiêu đề bài học không được để trống")
                .MaximumLength(200).WithMessage("Tiêu đề bài học không được vượt quá 200 ký tự");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));
        }
    }

    public class CreateLessonRequestValidator : AbstractValidator<CreateLessonRequest>
    {
        public CreateLessonRequestValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Tiêu đề bài học không được để trống")
                .MaximumLength(200).WithMessage("Tiêu đề bài học không được vượt quá 200 ký tự");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));
        }
    }

    public class UpdateLessonDtoValidator : AbstractValidator<UpdateLessonDto>
    {
        public UpdateLessonDtoValidator()
        {
            RuleFor(x => x.Title)
                .MaximumLength(200).WithMessage("Tiêu đề bài học không được vượt quá 200 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Title));

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));

            RuleFor(x => x.OrderIndex)
                .GreaterThanOrEqualTo(0).WithMessage("Thứ tự phải lớn hơn hoặc bằng 0")
                .When(x => x.OrderIndex.HasValue);
        }
    }

    public class UpdateLessonFormDtoValidator : AbstractValidator<UpdateLessonFormDto>
    {
        public UpdateLessonFormDtoValidator()
        {
            RuleFor(x => x.Title)
                .MaximumLength(200).WithMessage("Tiêu đề bài học không được vượt quá 200 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Title));

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));
        }
    }

    public class CreateSubLessonDtoValidator : AbstractValidator<CreateSubLessonDto>
    {
        public CreateSubLessonDtoValidator()
        {
            RuleFor(x => x.LessonId)
                .GreaterThan(0).WithMessage("LessonId phải lớn hơn 0");

            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Tiêu đề bài học con không được để trống")
                .MaximumLength(200).WithMessage("Tiêu đề bài học con không được vượt quá 200 ký tự");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));

            RuleFor(x => x.Duration)
                .GreaterThanOrEqualTo(0).WithMessage("Thời lượng phải lớn hơn hoặc bằng 0");
        }
    }

    public class CreateSubLessonFormValidator : AbstractValidator<CreateSubLessonForm>
    {
        public CreateSubLessonFormValidator()
        {
            RuleFor(x => x.LessonId)
                .GreaterThan(0).WithMessage("LessonId phải lớn hơn 0");

            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Tiêu đề bài học con không được để trống")
                .MaximumLength(200).WithMessage("Tiêu đề bài học con không được vượt quá 200 ký tự");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));
        }
    }

    public class UpdateSubLessonDtoValidator : AbstractValidator<UpdateSubLessonDto>
    {
        public UpdateSubLessonDtoValidator()
        {
            RuleFor(x => x.Title)
                .MaximumLength(200).WithMessage("Tiêu đề bài học con không được vượt quá 200 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Title));

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));

            RuleFor(x => x.Duration)
                .GreaterThanOrEqualTo(0).WithMessage("Thời lượng phải lớn hơn hoặc bằng 0");

            RuleFor(x => x.OrderIndex)
                .GreaterThanOrEqualTo(0).WithMessage("Thứ tự phải lớn hơn hoặc bằng 0");
        }
    }

    public class UpdateSubLessonFormValidator : AbstractValidator<UpdateSubLessonForm>
    {
        public UpdateSubLessonFormValidator()
        {
            RuleFor(x => x.Title)
                .MaximumLength(200).WithMessage("Tiêu đề bài học con không được vượt quá 200 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Title));

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Mô tả không được vượt quá 1000 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Description));
        }
    }

    public class UpdateCourseStatusRequestValidator : AbstractValidator<UpdateCourseStatusRequest>
    {
        public UpdateCourseStatusRequestValidator()
        {
            RuleFor(x => x.Status)
                .NotEmpty().WithMessage("Status không được để trống")
                .MaximumLength(30).WithMessage("Status không được vượt quá 30 ký tự")
                .Must(s => new[] { "Pending", "Approved", "Rejected" }.Contains(s))
                .WithMessage("Status phải là Pending, Approved hoặc Rejected");

            RuleFor(x => x.RejectionReason)
                .NotEmpty().WithMessage("Lý do từ chối không được để trống khi Status là Rejected")
                .MaximumLength(1000).WithMessage("Lý do từ chối không được vượt quá 1000 ký tự")
                .When(x => x.Status == "Rejected");
        }
    }
}

