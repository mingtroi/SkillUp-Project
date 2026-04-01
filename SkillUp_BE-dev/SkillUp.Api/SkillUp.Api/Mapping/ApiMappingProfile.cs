using AutoMapper;
using SkillUp.Application.DTOs;
using SkillUp.Domain.Entities;

namespace SkillUp.Api.Mapping
{
    public class ApiMappingProfile : Profile
    {
        public ApiMappingProfile()
        {
            CreateMap<User, UserResponse>()
                .ForMember(dest => dest.Roles, opt => opt.Ignore());

            // LearningPath mappings
            CreateMap<LearningPath, LearningPathResponse>()
                .ForMember(dest => dest.CreatedByName, opt => opt.MapFrom(src => src.Creator.FullName))
                .ForMember(dest => dest.CourseCount, opt => opt.MapFrom(src => src.LearningPathItems.Count))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => 
                    src.Status == Domain.Enums.LearningPathStatus.Active ? "Active" : "Inactive"))
                .ForMember(dest => dest.Level, opt => opt.MapFrom(src => src.TargetLevelLookup != null ? src.TargetLevelLookup.Name : src.Level))
                .ForMember(dest => dest.LevelId, opt => opt.MapFrom(src => src.LevelId))
                .ForMember(dest => dest.EnrollmentCount, opt => opt.Ignore()); // Will be set manually in service

            CreateMap<CreateLearningPathDto, LearningPath>()
                .ForMember(dest => dest.LearningPathId, opt => opt.Ignore())
                .ForMember(dest => dest.Level, opt => opt.Ignore()) // Will be set from ResolveUserLevelAsync
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.Creator, opt => opt.Ignore())
                .ForMember(dest => dest.TargetLevelLookup, opt => opt.Ignore())
                .ForMember(dest => dest.LearningPathItems, opt => opt.Ignore());

            CreateMap<UpdateLearningPathDto, LearningPath>()
                .ForMember(dest => dest.LearningPathId, opt => opt.Ignore())
                .ForMember(dest => dest.Level, opt => opt.Ignore()) // Will be set from ResolveUserLevelAsync
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.Creator, opt => opt.Ignore())
                .ForMember(dest => dest.TargetLevelLookup, opt => opt.Ignore())
                .ForMember(dest => dest.LearningPathItems, opt => opt.Ignore())
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

            // LearningPathItem mappings
            CreateMap<LearningPathItem, LearningPathItemResponse>()
                .ForMember(dest => dest.CourseName, opt => opt.MapFrom(src => src.Course.Name))
                .ForMember(dest => dest.ProgressPct, opt => opt.Ignore()) // Will be set manually from CourseEnrollments
                .ForMember(dest => dest.EnrollmentStatus, opt => opt.Ignore()); // Will be set manually from CourseEnrollments

            CreateMap<CreateLearningPathItemDto, LearningPathItem>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.LearningPathId, opt => opt.Ignore())
                .ForMember(dest => dest.LearningPath, opt => opt.Ignore())
                .ForMember(dest => dest.Course, opt => opt.Ignore());

            CreateMap<UpdateLearningPathItemDto, LearningPathItem>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.LearningPathId, opt => opt.Ignore())
                .ForMember(dest => dest.LearningPath, opt => opt.Ignore())
                .ForMember(dest => dest.Course, opt => opt.Ignore())
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

            // Progress mappings
            CreateMap<LearningProgress, CourseProgressDto>();
            CreateMap<LessonProgress, LessonProgressDto>();
            CreateMap<SubLessonProgress, SubLessonProgressDto>();
            
            CreateMap<Course, CourseDto>()
                .ForMember(dest => dest.CreatedByName, opt => opt.MapFrom(src => src.Creator != null ? src.Creator.FullName : string.Empty))
                .ForMember(dest => dest.LecturerImageUrl, opt => opt.MapFrom(src => src.Creator != null ? src.Creator.AvatarUrl : null))
                .ForMember(dest => dest.IsEnrolled, opt => opt.Ignore())
                .ForMember(dest => dest.Deadline, opt => opt.Ignore())
                .ForMember(dest => dest.ProgressPct, opt => opt.Ignore())
                .ForMember(dest => dest.ProgressStatus, opt => opt.Ignore())
                .ForMember(dest => dest.CompletedLessons, opt => opt.Ignore())
                .ForMember(dest => dest.TotalLessons, opt => opt.Ignore())
                .ForMember(dest => dest.Lessons, opt => opt.Ignore())
                .ForMember(dest => dest.Documents, opt => opt.Ignore())
                .ForMember(dest => dest.Quiz, opt => opt.Ignore());

            CreateMap<Lesson, LessonDto>().ReverseMap();

            // SubLesson mappings
            CreateMap<SubLesson, SubLessonDto>()
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description ?? ""));
            CreateMap<SubLessonDto, SubLesson>();

            CreateMap<CreateSubLessonDto, SubLesson>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.LessonId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.Lesson, opt => opt.Ignore())
                .ForMember(dest => dest.Creator, opt => opt.Ignore());

            CreateMap<UpdateSubLessonDto, SubLesson>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.LessonId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.Lesson, opt => opt.Ignore())
                .ForMember(dest => dest.Creator, opt => opt.Ignore())
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

            CreateMap<Enrollment, EnrollmentDto>()
                .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => src.User.FullName))
                .ForMember(dest => dest.CourseName, opt => opt.MapFrom(src => src.Course.Name))
                .ForMember(dest => dest.Lessons, opt => opt.MapFrom(src => src.Course.Lessons));

            CreateMap<CreateEnrollmentDto, Enrollment>();

            // LearningPathEnrollment mappings
            CreateMap<LearningPathEnrollment, LearningPathEnrollmentDto>()
                .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => src.User.FullName))
                .ForMember(dest => dest.LearningPathName, opt => opt.MapFrom(src => src.LearningPath.Name))
                .ForMember(dest => dest.Items, opt => opt.MapFrom(src => src.LearningPath.LearningPathItems))
                .ForMember(dest => dest.EnrollmentType, opt => opt.MapFrom(src => src.EnrollmentType ?? "self-enrolled"));

            // Quiz mappings
            CreateMap<Quiz, QuizDto>()
                .ForMember(dest => dest.CourseName, opt => opt.MapFrom(src => src.Course.Name))
                .ForMember(dest => dest.Questions, opt => opt.MapFrom(src => src.Questions.Where(q => !q.IsDeleted).OrderBy(q => q.OrderIndex)));

            CreateMap<CreateQuizDto, Quiz>()
                .ForMember(dest => dest.QuizId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.Course, opt => opt.Ignore())
                .ForMember(dest => dest.Questions, opt => opt.Ignore())
                .ForMember(dest => dest.QuizAttempts, opt => opt.Ignore());

            CreateMap<UpdateQuizDto, Quiz>()
                .ForMember(dest => dest.QuizId, opt => opt.Ignore())
                .ForMember(dest => dest.CourseId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.Course, opt => opt.Ignore())
                .ForMember(dest => dest.Questions, opt => opt.Ignore())
                .ForMember(dest => dest.QuizAttempts, opt => opt.Ignore())
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

            // Question mappings
            CreateMap<Question, QuestionDto>()
                .ForMember(dest => dest.AnswerOptions, opt => opt.MapFrom(src => src.AnswerOptions.OrderBy(a => a.OptionId)));

            CreateMap<CreateQuestionDto, Question>()
                .ForMember(dest => dest.QuestionId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.Quiz, opt => opt.Ignore())
                .ForMember(dest => dest.AnswerOptions, opt => opt.Ignore()) // CRITICAL: Prevent duplicate answers
                .ForMember(dest => dest.QuizAttemptAnswers, opt => opt.Ignore());

            CreateMap<UpdateQuestionDto, Question>()
                .ForMember(dest => dest.QuestionId, opt => opt.Ignore())
                .ForMember(dest => dest.QuizId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.Quiz, opt => opt.Ignore())
                .ForMember(dest => dest.AnswerOptions, opt => opt.Ignore())
                .ForMember(dest => dest.QuizAttemptAnswers, opt => opt.Ignore())
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

            // AnswerOption mappings
            CreateMap<AnswerOption, AnswerOptionDto>();

            CreateMap<CreateAnswerOptionDto, AnswerOption>()
                .ForMember(dest => dest.OptionId, opt => opt.Ignore())
                .ForMember(dest => dest.QuestionId, opt => opt.Ignore())
                .ForMember(dest => dest.Question, opt => opt.Ignore())
                .ForMember(dest => dest.QuizAttemptAnswers, opt => opt.Ignore());

            CreateMap<UpdateAnswerOptionDto, AnswerOption>()
                .ForMember(dest => dest.QuestionId, opt => opt.Ignore())
                .ForMember(dest => dest.Question, opt => opt.Ignore())
                .ForMember(dest => dest.QuizAttemptAnswers, opt => opt.Ignore())
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

            // QuizAttempt mappings
            CreateMap<QuizAttempt, QuizAttemptDto>()
                .ForMember(dest => dest.QuizTitle, opt => opt.MapFrom(src => src.Quiz.Title))
                .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => src.User.FullName))
                .ForMember(dest => dest.Answers, opt => opt.MapFrom(src => src.QuizAttemptAnswers));

            CreateMap<StartQuizAttemptDto, QuizAttempt>()
                .ForMember(dest => dest.AttemptId, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.StartedAt, opt => opt.Ignore())
                .ForMember(dest => dest.SubmittedAt, opt => opt.Ignore())
                .ForMember(dest => dest.Score, opt => opt.Ignore())
                .ForMember(dest => dest.Passed, opt => opt.Ignore())
                .ForMember(dest => dest.Quiz, opt => opt.Ignore())
                .ForMember(dest => dest.User, opt => opt.Ignore())
                .ForMember(dest => dest.QuizAttemptAnswers, opt => opt.Ignore());

            // QuizAttemptAnswer mappings
            CreateMap<QuizAttemptAnswer, QuizAttemptAnswerDto>()
                .ForMember(dest => dest.QuestionTitle, opt => opt.MapFrom(src => src.Question.Title))
                .ForMember(dest => dest.SelectedOptionContent, opt => opt.MapFrom(src => src.SelectedOption != null ? src.SelectedOption.Content : null));

            CreateMap<QuizAnswerDto, QuizAttemptAnswer>()
                .ForMember(dest => dest.AttemptAnswerId, opt => opt.Ignore())
                .ForMember(dest => dest.AttemptId, opt => opt.Ignore())
                .ForMember(dest => dest.IsCorrect, opt => opt.Ignore())
                .ForMember(dest => dest.Attempt, opt => opt.Ignore())
                .ForMember(dest => dest.Question, opt => opt.Ignore())
                .ForMember(dest => dest.SelectedOption, opt => opt.Ignore());

            // Feedback mappings
            CreateMap<Feedback, FeedbackDto>()
                .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => src.User.FullName))
                .ForMember(dest => dest.UserAvatarUrl, opt => opt.MapFrom(src => src.User.AvatarUrl))
                .ForMember(dest => dest.CourseName, opt => opt.MapFrom(src => src.Course.Name))
                .ForMember(dest => dest.Comments, opt => opt.MapFrom(src => src.Comments.Where(c => !c.IsDeleted).OrderBy(c => c.CreatedAt)));

            CreateMap<CreateFeedbackDto, Feedback>()
                .ForMember(dest => dest.FeedbackId, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.User, opt => opt.Ignore())
                .ForMember(dest => dest.Course, opt => opt.Ignore())
                .ForMember(dest => dest.Comments, opt => opt.Ignore());

            CreateMap<UpdateFeedbackDto, Feedback>()
                .ForMember(dest => dest.FeedbackId, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.CourseId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.User, opt => opt.Ignore())
                .ForMember(dest => dest.Course, opt => opt.Ignore())
                .ForMember(dest => dest.Comments, opt => opt.Ignore())
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

            // Comment mappings
            CreateMap<Comment, CommentDto>()
                .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => src.User.FullName))
                .ForMember(dest => dest.UserAvatarUrl, opt => opt.MapFrom(src => src.User.AvatarUrl));

            CreateMap<CreateCommentDto, Comment>()
                .ForMember(dest => dest.CommentId, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.User, opt => opt.Ignore())
                .ForMember(dest => dest.Feedback, opt => opt.Ignore());

            CreateMap<UpdateCommentDto, Comment>()
                .ForMember(dest => dest.CommentId, opt => opt.Ignore())
                .ForMember(dest => dest.FeedbackId, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.User, opt => opt.Ignore())
                .ForMember(dest => dest.Feedback, opt => opt.Ignore())
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));
        }

    }
}


