//using FluentValidation;
//using SkillUp.Application.DTOs;

//namespace SkillUp.Api.Validators
//{
//    public class CreateQuizDtoValidator : AbstractValidator<CreateQuizDto>
//    {
//        public CreateQuizDtoValidator()
//        {
//            RuleFor(x => x.CourseId)
//                .GreaterThan(0).WithMessage("CourseId phải lớn hơn 0");

//            RuleFor(x => x.Title)
//                .NotEmpty().WithMessage("Tiêu đề quiz không được để trống")
//                .MaximumLength(200).WithMessage("Tiêu đề quiz không được vượt quá 200 ký tự");

//            RuleFor(x => x.PassScore)
//                .InclusiveBetween(0, 100).WithMessage("Điểm đậu phải từ 0 đến 100");

//            RuleFor(x => x.AttemptLimit)
//                .GreaterThanOrEqualTo(1).WithMessage("Số lần thử phải lớn hơn hoặc bằng 1");

//            // Validate nested questions nếu có
//            RuleForEach(x => x.Questions)
//                .SetValidator(new CreateQuestionDtoValidator())
//                .When(x => x.Questions != null && x.Questions.Any());
//        }
//    }

//    //    public class UpdateQuizDtoValidator : AbstractValidator<UpdateQuizDto>
//    //    {
//    //        public UpdateQuizDtoValidator()
//    //        {
//    //            RuleFor(x => x.Title)
//    //                .MaximumLength(200).WithMessage("Tiêu đề quiz không được vượt quá 200 ký tự")
//    //                .When(x => !string.IsNullOrEmpty(x.Title));

//    //            RuleFor(x => x.PassScore)
//    //                .InclusiveBetween(0, 100).WithMessage("Điểm đậu phải từ 0 đến 100")
//    //                .When(x => x.PassScore.HasValue);

//    //            RuleFor(x => x.AttemptLimit)
//    //                .GreaterThanOrEqualTo(1).WithMessage("Số lần thử phải lớn hơn hoặc bằng 1")
//    //                .When(x => x.AttemptLimit.HasValue);
//    //        }
//    //    }

//    public class CreateQuestionDtoValidator : AbstractValidator<CreateQuestionDto>
//    {
//        public CreateQuestionDtoValidator()
//        {
//            // QuizId có thể = 0 khi tạo quiz cùng questions (sẽ được set trong service)
//            // Chỉ validate QuizId khi tạo question riêng (QuizId > 0)
//            RuleFor(x => x.QuizId)
//                .GreaterThan(0).WithMessage("QuizId phải lớn hơn 0")
//                .When(x => x.QuizId > 0); // Chỉ validate khi QuizId được set (tạo question riêng)

//            RuleFor(x => x.Title)
//                .NotEmpty().WithMessage("Tiêu đề câu hỏi không được để trống")
//                .MaximumLength(500).WithMessage("Tiêu đề câu hỏi không được vượt quá 500 ký tự");

//            RuleFor(x => x.QuestionType)
//                .IsInEnum().WithMessage("Loại câu hỏi không hợp lệ");

//            RuleFor(x => x.Points)
//                .GreaterThanOrEqualTo(0).WithMessage("Điểm số phải lớn hơn hoặc bằng 0");

//            RuleFor(x => x.OrderIndex)
//                .GreaterThanOrEqualTo(1).WithMessage("Thứ tự phải lớn hơn hoặc bằng 1");

//            // Chỉ validate AnswerOptions nếu không phải Text
//            RuleFor(x => x.AnswerOptions)
//                .NotEmpty().WithMessage("Câu hỏi phải có ít nhất 1 đáp án")
//                .When(x => x.QuestionType != SkillUp.Domain.Enums.QuestionType.Text);

//            RuleFor(x => x.AnswerOptions)
//                .Must(HaveAtLeastOneCorrectAnswer).WithMessage("Câu hỏi phải có ít nhất 1 đáp án đúng")
//                .When(x => x.QuestionType != SkillUp.Domain.Enums.QuestionType.Text && x.AnswerOptions != null && x.AnswerOptions.Any());
//        }

//        private bool HaveAtLeastOneCorrectAnswer(List<CreateAnswerOptionDto> answerOptions)
//        {
//            return answerOptions.Any(a => a.IsCorrect);
//        }
//    }

//    //    public class UpdateQuestionDtoValidator : AbstractValidator<UpdateQuestionDto>
//    //    {
//    //        public UpdateQuestionDtoValidator()
//    //        {
//    //            RuleFor(x => x.Title)
//    //                .MaximumLength(500).WithMessage("Tiêu đề câu hỏi không được vượt quá 500 ký tự")
//    //                .When(x => !string.IsNullOrEmpty(x.Title));

//    //            RuleFor(x => x.QuestionType)
//    //                .IsInEnum().WithMessage("Loại câu hỏi không hợp lệ")
//    //                .When(x => x.QuestionType.HasValue);

//    //            RuleFor(x => x.Points)
//    //                .GreaterThanOrEqualTo(0).WithMessage("Điểm số phải lớn hơn hoặc bằng 0")
//    //                .When(x => x.Points.HasValue);

//    //            RuleFor(x => x.OrderIndex)
//    //                .GreaterThanOrEqualTo(1).WithMessage("Thứ tự phải lớn hơn hoặc bằng 1")
//    //                .When(x => x.OrderIndex.HasValue);

//    //            RuleFor(x => x.AnswerOptions)
//    //                .Must(HaveAtLeastOneCorrectAnswer).WithMessage("Câu hỏi phải có ít nhất 1 đáp án đúng")
//    //                .When(x => x.AnswerOptions != null && x.AnswerOptions.Any());
//    //        }

//    //        private bool HaveAtLeastOneCorrectAnswer(List<UpdateAnswerOptionDto>? answerOptions)
//    //        {
//    //            if (answerOptions == null || !answerOptions.Any()) return true;
//    //            return answerOptions.Any(a => a.IsCorrect == true);
//    //        }
//    //    }

//    //    public class CreateAnswerOptionDtoValidator : AbstractValidator<CreateAnswerOptionDto>
//    //    {
//    //        public CreateAnswerOptionDtoValidator()
//    //        {
//    //            RuleFor(x => x.Content)
//    //                .NotEmpty().WithMessage("Nội dung đáp án không được để trống")
//    //                .MaximumLength(500).WithMessage("Nội dung đáp án không được vượt quá 500 ký tự");
//    //        }
//    //    }

//    //    public class UpdateAnswerOptionDtoValidator : AbstractValidator<UpdateAnswerOptionDto>
//    //    {
//    //        public UpdateAnswerOptionDtoValidator()
//    //        {
//    //            RuleFor(x => x.OptionId)
//    //                .GreaterThan(0).WithMessage("OptionId phải lớn hơn 0");

//    //            RuleFor(x => x.Content)
//    //                .MaximumLength(500).WithMessage("Nội dung đáp án không được vượt quá 500 ký tự")
//    //                .When(x => !string.IsNullOrEmpty(x.Content));
//    //        }
//    //    }

//    //    public class StartQuizAttemptDtoValidator : AbstractValidator<StartQuizAttemptDto>
//    //    {
//    //        public StartQuizAttemptDtoValidator()
//    //        {
//    //            RuleFor(x => x.QuizId)
//    //                .GreaterThan(0).WithMessage("QuizId phải lớn hơn 0");
//    //        }
//    //    }

//    //    public class SubmitQuizAttemptDtoValidator : AbstractValidator<SubmitQuizAttemptDto>
//    //    {
//    //        public SubmitQuizAttemptDtoValidator()
//    //        {
//    //            RuleFor(x => x.AttemptId)
//    //                .GreaterThan(0).WithMessage("AttemptId phải lớn hơn 0");

//    //            RuleFor(x => x.Answers)
//    //                .NotEmpty().WithMessage("Phải có ít nhất 1 câu trả lời");
//    //        }
//    //    }

//    //    public class QuizAnswerDtoValidator : AbstractValidator<QuizAnswerDto>
//    //    {
//    //        public QuizAnswerDtoValidator()
//    //        {
//    //            RuleFor(x => x.QuestionId)
//    //                .GreaterThan(0).WithMessage("QuestionId phải lớn hơn 0");

//    //            RuleFor(x => x.AnswerText)
//    //                .MaximumLength(1000).WithMessage("Câu trả lời không được vượt quá 1000 ký tự")
//    //                .When(x => !string.IsNullOrEmpty(x.AnswerText));
//    //        }
//    //    }
//}
