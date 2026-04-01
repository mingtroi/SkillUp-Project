using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SkillUp.Application.DTOs;
using SkillUp.Application.Interfaces;
using SkillUp.Application.Exceptions;
using SkillUp.Domain.Entities;
using SkillUp.Domain.Constants;

namespace SkillUp.Application.Services
{
    public class QuizService : IQuizService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILearningPathEnrollmentService? _learningPathEnrollmentService;

        public QuizService(IUnitOfWork unitOfWork, IMapper mapper, ILearningPathEnrollmentService? learningPathEnrollmentService = null)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _learningPathEnrollmentService = learningPathEnrollmentService;
        }

        public async Task<PagedResult<QuizDto>> GetQuizzesAsync(int page = 1, int pageSize = 10, string? search = null)
        {
            // Use GetQueryable to support Include for eager loading
            var query = _unitOfWork.Quizzes
                .GetQueryable()
                .Include(q => q.Course)
                .Include(q => q.Questions.Where(qs => !qs.IsDeleted))
                .Where(q => !q.IsDeleted);

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(q => q.Title.Contains(search) || q.Course.Name.Contains(search));
            }

            var totalCount = await query.CountAsync();
            var pagedQuizzes = await query
                .OrderByDescending(q => q.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var quizDtos = _mapper.Map<List<QuizDto>>(pagedQuizzes);

            return new PagedResult<QuizDto>
            {
                Items = quizDtos,
                Total = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<QuizDto?> GetQuizByIdAsync(int quizId)
        {
            var quizzes = await _unitOfWork.Quizzes.FindAsync(q => q.QuizId == quizId && !q.IsDeleted);
            var quiz = quizzes.FirstOrDefault();
            
            if (quiz == null) return null;

            // Load related data
            var courses = await _unitOfWork.Courses.FindAsync(c => c.CourseId == quiz.CourseId);
            quiz.Course = courses.FirstOrDefault();
            var questions = await _unitOfWork.Questions.FindAsync(q => q.QuizId == quizId && !q.IsDeleted);
            quiz.Questions = questions.ToList();

            foreach (var question in quiz.Questions)
            {
                var options = await _unitOfWork.AnswerOptions.FindAsync(a => a.QuestionId == question.QuestionId);
                question.AnswerOptions = options.ToList();
            }

            return _mapper.Map<QuizDto>(quiz);
        }

        public async Task<QuizDto?> GetQuizByCourseIdAsync(int courseId)
        {
            var quizzes = await _unitOfWork.Quizzes.FindAsync(q => q.CourseId == courseId && !q.IsDeleted);
            var quiz = quizzes.FirstOrDefault();

            if (quiz == null) return null;

            // Load related data
            var course = await _unitOfWork.Courses.FindAsync(c => c.CourseId == quiz.CourseId);
            quiz.Course = course.FirstOrDefault();
            var questions = await _unitOfWork.Questions.FindAsync(q => q.QuizId == quiz.QuizId && !q.IsDeleted);
            quiz.Questions = questions.OrderBy(q => q.OrderIndex).ToList();

            foreach (var question in quiz.Questions)
            {
                var options = await _unitOfWork.AnswerOptions.FindAsync(a => a.QuestionId == question.QuestionId);
                question.AnswerOptions = options.ToList();
            }

            return _mapper.Map<QuizDto>(quiz);
        }

        public async Task<QuizDto?> CreateQuizAsync(CreateQuizDto createQuizDto, int createdBy)
        {
            // Validation: Check if course already has a quiz
            var existingQuizzes = await _unitOfWork.Quizzes.FindAsync(q => q.CourseId == createQuizDto.CourseId && !q.IsDeleted);
            if (existingQuizzes.Any())
            {
                throw new DuplicateException(
                    $"Khóa học với ID {createQuizDto.CourseId} đã có quiz. Mỗi khóa học chỉ được có 1 quiz duy nhất.",
                    "Quiz",
                    "CourseId",
                    createQuizDto.CourseId
                );
            }

            var quiz = _mapper.Map<Quiz>(createQuizDto);
            quiz.CreatedAt = DateTime.UtcNow;

            await _unitOfWork.Quizzes.AddAsync(quiz);
            await _unitOfWork.SaveChangesAsync();

            // Nếu có questions, tạo cùng lúc
            if (createQuizDto.Questions != null && createQuizDto.Questions.Any())
            {
                foreach (var questionDto in createQuizDto.Questions)
                {
                    questionDto.QuizId = quiz.QuizId;
                    await CreateQuestionAsync(questionDto);
                }
            }

            return await GetQuizByIdAsync(quiz.QuizId);
        }

        public async Task<QuizDto?> UpdateQuizAsync(int quizId, UpdateQuizDto updateQuizDto)
        {
            var quizzes = await _unitOfWork.Quizzes.FindAsync(q => q.QuizId == quizId && !q.IsDeleted);
            var quiz = quizzes.FirstOrDefault();
            if (quiz == null) return null;

            // Validation: Sử dụng ValidateQuizCanBeModifiedAsync để check:
            // - Course status (Approved/Pending → không cho sửa, Rejected → cho phép sửa)
            // - Submitted attempts (chỉ check nếu course không phải "Rejected")
            await ValidateQuizCanBeModifiedAsync(quizId);

            _mapper.Map(updateQuizDto, quiz);
            quiz.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync();
            return await GetQuizByIdAsync(quizId);
        }

        public async Task<bool> DeleteQuizAsync(int quizId)
        {
            var quizzes = await _unitOfWork.Quizzes.FindAsync(q => q.QuizId == quizId && !q.IsDeleted);
            var quiz = quizzes.FirstOrDefault();
            if (quiz == null) return false;

            // Validation: Sử dụng ValidateQuizCanBeModifiedAsync để check:
            // - Course status (Approved/Pending → không cho xóa, Rejected → cho phép xóa)
            // - Submitted attempts (chỉ check nếu course không phải "Rejected")
            await ValidateQuizCanBeModifiedAsync(quizId);

            quiz.IsDeleted = true;
            quiz.UpdatedAt = DateTime.UtcNow;

            // Soft delete all questions
            var questions = await _unitOfWork.Questions.FindAsync(q => q.QuizId == quizId && !q.IsDeleted);

            foreach (var question in questions)
            {
                question.IsDeleted = true;
                question.UpdatedAt = DateTime.UtcNow;
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RestoreQuizAsync(int quizId)
        {
            var quizzes = await _unitOfWork.Quizzes.FindAsync(q => q.QuizId == quizId && q.IsDeleted);
            var quiz = quizzes.FirstOrDefault();
            if (quiz == null) return false;

            quiz.IsDeleted = false;
            quiz.UpdatedAt = DateTime.UtcNow;

            // Restore all questions
            var questions = await _unitOfWork.Questions.FindAsync(q => q.QuizId == quizId && q.IsDeleted);

            foreach (var question in questions)
            {
                question.IsDeleted = false;
                question.UpdatedAt = DateTime.UtcNow;
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<List<QuestionDto>> GetQuestionsByQuizIdAsync(int quizId)
        {
            var questions = await _unitOfWork.Questions.FindAsync(q => q.QuizId == quizId && !q.IsDeleted);
            var orderedQuestions = questions.OrderBy(q => q.OrderIndex).ToList();

            foreach (var question in orderedQuestions)
            {
                var options = await _unitOfWork.AnswerOptions.FindAsync(a => a.QuestionId == question.QuestionId);
                question.AnswerOptions = options.ToList();
            }

            return _mapper.Map<List<QuestionDto>>(orderedQuestions);
        }

        public async Task<QuestionDto?> GetQuestionByIdAsync(int questionId)
        {
            var question = await _unitOfWork.Questions
                .GetQueryable()
                .Include(q => q.AnswerOptions)
                .FirstOrDefaultAsync(q => q.QuestionId == questionId && !q.IsDeleted);

            if (question == null) return null;

            return _mapper.Map<QuestionDto>(question);
        }

        public async Task<QuestionDto?> CreateQuestionAsync(CreateQuestionDto createQuestionDto)
        {
            var question = _mapper.Map<Question>(createQuestionDto);
            question.CreatedAt = DateTime.UtcNow;

            await _unitOfWork.Questions.AddAsync(question);
            await _unitOfWork.SaveChangesAsync();

            // Add answer options (nếu có)
            if (createQuestionDto.AnswerOptions != null && createQuestionDto.AnswerOptions.Any())
            {
                foreach (var optionDto in createQuestionDto.AnswerOptions)
                {
                    var option = _mapper.Map<AnswerOption>(optionDto);
                    option.QuestionId = question.QuestionId;
                    await _unitOfWork.AnswerOptions.AddAsync(option);
                }
            }

            await _unitOfWork.SaveChangesAsync();
            return await GetQuestionByIdAsync(question.QuestionId);
        }

        public async Task<List<QuestionDto>> BatchCreateQuestionsAsync(int quizId, List<CreateQuestionDto> questions)
        {
            var createdQuestions = new List<QuestionDto>();

            foreach (var questionDto in questions)
            {
                questionDto.QuizId = quizId;
                var created = await CreateQuestionAsync(questionDto);
                if (created != null)
                {
                    createdQuestions.Add(created);
                }
            }

            return createdQuestions;
        }

        public async Task<QuestionDto?> UpdateQuestionAsync(int questionId, UpdateQuestionDto updateQuestionDto)
        {
            var questions = await _unitOfWork.Questions.FindAsync(q => q.QuestionId == questionId && !q.IsDeleted);
            var question = questions.FirstOrDefault();
            if (question == null) return null;

            // Validation: Không cho sửa question nếu quiz/course đã approved hoặc có submitted attempts
            await ValidateQuizCanBeModifiedAsync(question.QuizId);

            // Store original question type before mapping (in case it changes)
            var originalQuestionType = question.QuestionType;
            
            _mapper.Map(updateQuestionDto, question);
            question.UpdatedAt = DateTime.UtcNow;

            // Determine final question type (use new type if provided, otherwise keep original)
            var finalQuestionType = updateQuestionDto.QuestionType ?? originalQuestionType;

            // Update answer options logic:
            // - If AnswerOptions is null → preserve existing options (don't touch them)
            // - If AnswerOptions is empty list:
            //   * For Text questions → preserve existing options
            //   * For other types → clear all options
            // - If AnswerOptions has data → replace all options
            // - For Text questions: also preserve if new options are invalid (no correct answer or empty content)
            if (updateQuestionDto.AnswerOptions != null)
            {
                // For Text questions, preserve existing options if:
                // 1. New options list is empty, OR
                // 2. No valid correct answer (no option with IsCorrect=true and non-empty Content)
                bool shouldPreserveTextOptions = false;
                if (finalQuestionType == Domain.Enums.QuestionType.Text)
                {
                    if (updateQuestionDto.AnswerOptions.Count == 0)
                    {
                        shouldPreserveTextOptions = true;
                    }
                    else
                    {
                        // Check if there's at least one valid correct answer
                        var hasValidCorrectAnswer = updateQuestionDto.AnswerOptions.Any(opt => 
                            opt.IsCorrect == true && 
                            !string.IsNullOrWhiteSpace(opt.Content));
                        
                        if (!hasValidCorrectAnswer)
                        {
                            // No valid correct answer provided, preserve existing options
                            shouldPreserveTextOptions = true;
                        }
                    }
                }

                if (shouldPreserveTextOptions)
                {
                    // Don't delete existing options for Text questions
                    // This preserves the correct answer text
                }
                else
                {
                    // Remove existing options
                    var existingOptions = await _unitOfWork.AnswerOptions.FindAsync(a => a.QuestionId == questionId);

                    foreach (var option in existingOptions)
                    {
                        await _unitOfWork.AnswerOptions.DeleteAsync(option);
                    }

                    // Add new options (if any)
                    foreach (var optionDto in updateQuestionDto.AnswerOptions)
                    {
                        var option = _mapper.Map<AnswerOption>(optionDto);
                        option.QuestionId = questionId;
                        await _unitOfWork.AnswerOptions.AddAsync(option);
                    }
                }
            }
            // If AnswerOptions is null, do nothing - preserve existing options

            await _unitOfWork.SaveChangesAsync();
            return await GetQuestionByIdAsync(questionId);
        }

        public async Task<bool> DeleteQuestionAsync(int questionId)
        {
            var questions = await _unitOfWork.Questions.FindAsync(q => q.QuestionId == questionId && !q.IsDeleted);
            var question = questions.FirstOrDefault();
            if (question == null) return false;

            // Validation: Không cho xóa question nếu quiz/course đã approved hoặc có submitted attempts
            await ValidateQuizCanBeModifiedAsync(question.QuizId);

            question.IsDeleted = true;
            question.UpdatedAt = DateTime.UtcNow;

            // Hard delete answer options
            var options = await _unitOfWork.AnswerOptions.FindAsync(a => a.QuestionId == questionId);

            foreach (var option in options)
            {
                await _unitOfWork.AnswerOptions.DeleteAsync(option);
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<List<AnswerOptionDto>> GetAnswerOptionsByQuestionIdAsync(int questionId)
        {
            var options = await _unitOfWork.AnswerOptions.FindAsync(a => a.QuestionId == questionId);
            var orderedOptions = options.OrderBy(a => a.OptionId).ToList();

            return _mapper.Map<List<AnswerOptionDto>>(orderedOptions);
        }

        public async Task<AnswerOptionDto?> CreateAnswerOptionAsync(int questionId, CreateAnswerOptionDto createAnswerOptionDto)
        {
            var option = _mapper.Map<AnswerOption>(createAnswerOptionDto);
            option.QuestionId = questionId;

            await _unitOfWork.AnswerOptions.AddAsync(option);
            await _unitOfWork.SaveChangesAsync();

            return _mapper.Map<AnswerOptionDto>(option);
        }

        public async Task<AnswerOptionDto?> UpdateAnswerOptionAsync(int optionId, UpdateAnswerOptionDto updateAnswerOptionDto)
        {
            var options = await _unitOfWork.AnswerOptions.FindAsync(a => a.OptionId == optionId);
            var option = options.FirstOrDefault();
            if (option == null) return null;

            // Get question to find quizId
            var questions = await _unitOfWork.Questions.FindAsync(q => q.QuestionId == option.QuestionId && !q.IsDeleted);
            var question = questions.FirstOrDefault();
            if (question != null)
            {
                // Validation: Không cho sửa answer option nếu quiz/course đã approved hoặc có submitted attempts
                await ValidateQuizCanBeModifiedAsync(question.QuizId);
            }

            _mapper.Map(updateAnswerOptionDto, option);
            await _unitOfWork.SaveChangesAsync();

            return _mapper.Map<AnswerOptionDto>(option);
        }

        public async Task<bool> DeleteAnswerOptionAsync(int optionId)
        {
            var options = await _unitOfWork.AnswerOptions.FindAsync(a => a.OptionId == optionId);
            var option = options.FirstOrDefault();
            if (option == null) return false;

            // Get question to find quizId
            var questions = await _unitOfWork.Questions.FindAsync(q => q.QuestionId == option.QuestionId && !q.IsDeleted);
            var question = questions.FirstOrDefault();
            if (question != null)
            {
                // Validation: Không cho xóa answer option nếu quiz/course đã approved hoặc có submitted attempts
                await ValidateQuizCanBeModifiedAsync(question.QuizId);
            }

            await _unitOfWork.AnswerOptions.DeleteAsync(option);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Sync all questions in one transaction: delete + create + update
        /// This batch operation improves performance when editing quizzes with many questions
        /// </summary>
        public async Task<List<QuestionDto>> SyncQuestionsAsync(int quizId, SyncQuestionsDto syncDto)
        {
            // Verify quiz exists
            var quizzes = await _unitOfWork.Quizzes.FindAsync(q => q.QuizId == quizId && !q.IsDeleted);
            var quiz = quizzes.FirstOrDefault();
            if (quiz == null)
            {
                throw new NotFoundException($"Quiz với ID {quizId} không tồn tại.", "Quiz", quizId);
            }

            // Validation: Không cho sửa questions nếu quiz/course đã approved hoặc có submitted attempts
            await ValidateQuizCanBeModifiedAsync(quizId);

            // 1. Delete questions
            foreach (var questionId in syncDto.QuestionsToDelete)
            {
                await DeleteQuestionAsync(questionId);
            }

            // 2. Create new questions
            foreach (var createDto in syncDto.QuestionsToCreate)
            {
                createDto.QuizId = quizId;
                await CreateQuestionAsync(createDto);
            }

            // 3. Update existing questions
            foreach (var updateDto in syncDto.QuestionsToUpdate)
            {
                var updateQuestionDto = _mapper.Map<UpdateQuestionDto>(updateDto);
                await UpdateQuestionAsync(updateDto.QuestionId, updateQuestionDto);
            }

            // Return all current questions for this quiz
            return await GetQuestionsByQuizIdAsync(quizId);
        }

        public async Task<QuizAttemptDto?> StartQuizAttemptAsync(int quizId, int userId)
        {
            // Check if quiz exists and is not deleted
            var quizzes = await _unitOfWork.Quizzes.FindAsync(q => q.QuizId == quizId && !q.IsDeleted);
            var quiz = quizzes.FirstOrDefault();
            if (quiz == null) return null;

            // Check attempt limit
            var attempts = await _unitOfWork.QuizAttempts.FindAsync(a => a.QuizId == quizId && a.UserId == userId);
            var attemptCount = attempts.Count();

            if (attemptCount >= quiz.AttemptLimit)
            {
                throw new Exceptions.AttemptLimitExceededException(
                    $"Đã đạt giới hạn số lần thử ({quiz.AttemptLimit})",
                    quiz.AttemptLimit,
                    attemptCount
                );
            }

            var attempt = new QuizAttempt
            {
                QuizId = quizId,
                UserId = userId,
                StartedAt = DateTime.UtcNow
            };

            await _unitOfWork.QuizAttempts.AddAsync(attempt);
            await _unitOfWork.SaveChangesAsync();

            return await GetQuizAttemptByIdAsync(attempt.AttemptId, userId);
        }

        public async Task<QuizAttemptDto?> SubmitQuizAttemptAsync(int attemptId, SubmitQuizAttemptDto submitDto, int userId)
        {
            var attempts = await _unitOfWork.QuizAttempts.FindAsync(a => a.AttemptId == attemptId && a.UserId == userId);
            var attempt = attempts.FirstOrDefault();

            if (attempt == null || attempt.SubmittedAt.HasValue) return null;

            // Get quiz
            var quizzes = await _unitOfWork.Quizzes.FindAsync(q => q.QuizId == attempt.QuizId && !q.IsDeleted);
            var quiz = quizzes.FirstOrDefault();
            if (quiz == null) return null;

            // Get quiz questions with correct answers
            var questions = await _unitOfWork.Questions.FindAsync(q => q.QuizId == attempt.QuizId && !q.IsDeleted);

            decimal totalPoints = 0;
            decimal earnedPoints = 0;

            foreach (var question in questions)
            {
                totalPoints += question.Points;

                var userAnswer = submitDto.Answers.FirstOrDefault(a => a.QuestionId == question.QuestionId);
                if (userAnswer == null) continue;

                var attemptAnswer = new QuizAttemptAnswer
                {
                    AttemptId = attemptId,
                    QuestionId = question.QuestionId,
                    SelectedOptionId = userAnswer.SelectedOptionId,
                    AnswerText = userAnswer.AnswerText
                };

                // Check if answer is correct
                bool isCorrect = false;
                if ((question.QuestionType == Domain.Enums.QuestionType.MultipleChoice ||
                     question.QuestionType == Domain.Enums.QuestionType.SingleChoice ||
                     question.QuestionType == Domain.Enums.QuestionType.TrueFalse) &&
                    userAnswer.SelectedOptionId.HasValue)
                {
                    var options = await _unitOfWork.AnswerOptions.FindAsync(o => o.QuestionId == question.QuestionId);
                    var selectedOption = options.FirstOrDefault(o => o.OptionId == userAnswer.SelectedOptionId);
                    isCorrect = selectedOption?.IsCorrect ?? false;
                }
                else if (question.QuestionType == Domain.Enums.QuestionType.Text && 
                         !string.IsNullOrWhiteSpace(userAnswer.AnswerText))
                {
                    // For Text questions: compare user's answer with correct answer(s) in AnswerOptions
                    var options = await _unitOfWork.AnswerOptions.FindAsync(o => o.QuestionId == question.QuestionId);
                    var correctOptions = options.Where(o => o.IsCorrect).ToList();
                    
                    if (correctOptions.Any())
                    {
                        // Compare user answer with correct answers (case-insensitive, trim whitespace)
                        var userAnswerNormalized = userAnswer.AnswerText.Trim().ToLowerInvariant();
                        isCorrect = correctOptions.Any(opt => 
                            opt.Content.Trim().ToLowerInvariant() == userAnswerNormalized);
                    }
                    // If no correct answer defined, default to false (manual grading needed)
                }

                attemptAnswer.IsCorrect = isCorrect;
                if (isCorrect) earnedPoints += question.Points;

                await _unitOfWork.QuizAttemptAnswers.AddAsync(attemptAnswer);
            }

            // Calculate score and determine if passed
            attempt.Score = totalPoints > 0 ? (earnedPoints / totalPoints) * 100 : 0;
            attempt.Passed = attempt.Score >= quiz.PassScore;
            attempt.SubmittedAt = DateTime.UtcNow;

            // Lấy tất cả attempts đã submit của user cho quiz này
            var allUserAttempts = await _unitOfWork.QuizAttempts
                .FindAsync(a => a.QuizId == quiz.QuizId && a.UserId == userId && a.SubmittedAt.HasValue);
            
            // Tính số attempts đã submit (bao gồm attempt hiện tại vừa submit)
            var submittedAttemptsCount = allUserAttempts.Count() + 1; // +1 cho attempt hiện tại
            
            // Kiểm tra điều kiện để chuyển sang "Failed":
            // 1. Đã hết AttemptLimit (không còn attempts)
            // 2. Tất cả attempts đều fail (không có attempt nào pass)
            var hasReachedAttemptLimit = submittedAttemptsCount >= quiz.AttemptLimit;
            
            // Kiểm tra tất cả attempts đều fail (bao gồm cả attempt hiện tại)
            // Attempt hiện tại fail VÀ tất cả attempts trước đó đều fail
            var currentAttemptFailed = attempt.Passed.HasValue && !attempt.Passed.Value;
            var allPreviousAttemptsFailed = !allUserAttempts.Any(a => a.Passed == true);
            var allAttemptsFailed = currentAttemptFailed && allPreviousAttemptsFailed;
            
            // Nếu quiz pass (chỉ cần 1 lần pass là đủ, không cần đợi hết attempts)
            if (attempt.Passed.HasValue && attempt.Passed.Value)
            {
                // Kiểm tra xem có failed do deadline không
                var enrollment = await _unitOfWork.Enrollments
                    .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == quiz.CourseId && !e.IsDeleted);
                
                var isFailedByDeadline = false;
                if (enrollment != null && enrollment.Status == "Failed")
                {
                    var now = DateTime.UtcNow.AddHours(7);
                    if (enrollment.Deadline.HasValue && now > enrollment.Deadline.Value)
                    {
                        isFailedByDeadline = true;
                    }
                }
                
                var courseProgress = await _unitOfWork.LearningProgresses
                    .FirstOrDefaultAsync(p => p.UserId == userId && p.CourseId == quiz.CourseId && !p.IsDeleted);
                
                // Tạo LearningProgress nếu chưa có để đảm bảo đồng bộ dữ liệu
                if (courseProgress == null)
                {
                    courseProgress = new Domain.Entities.LearningProgress
                    {
                        UserId = userId,
                        CourseId = quiz.CourseId,
                        ProgressPct = 0,
                        Status = isFailedByDeadline ? "Failed" : "Completed",
                        LastAccessedAt = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow
                    };
                    await _unitOfWork.LearningProgresses.AddAsync(courseProgress);
                }
                else
                {
                    // Nếu failed do deadline: giữ nguyên "Failed" dù pass quiz
                    // Nếu failed do quiz: chuyển sang "Completed" khi pass quiz
                    if (isFailedByDeadline)
                    {
                        // Failed do deadline - luôn giữ status "Failed"
                        courseProgress.Status = "Failed";
                    }
                    else if (courseProgress.Status != "Failed")
                    {
                        // Không phải failed do deadline - chuyển sang "Completed"
                        courseProgress.Status = "Completed";
                    }
                    // Nếu failed do quiz thì giữ nguyên "Failed" (không chuyển sang Completed)
                    courseProgress.UpdatedAt = DateTime.UtcNow;
                    await _unitOfWork.LearningProgresses.UpdateAsync(courseProgress);
                }

                // Cập nhật Enrollment status để đồng bộ
                if (enrollment != null)
                {
                    // Nếu failed do deadline: luôn giữ "Failed"
                    // Nếu không phải failed do deadline: chuyển sang "Completed" khi pass quiz
                    if (isFailedByDeadline)
                    {
                        enrollment.Status = "Failed";
                    }
                    else if (enrollment.Status != "Failed")
                    {
                        enrollment.Status = "Completed";
                        enrollment.CompletedAt = DateTime.UtcNow;
                    }
                    // Nếu failed do quiz thì giữ nguyên "Failed"
                    enrollment.UpdatedAt = DateTime.UtcNow;
                    await _unitOfWork.Enrollments.UpdateAsync(enrollment);
                }

                // Trigger: Nếu course completed (pass quiz), check và update Learning Path status
                if (_learningPathEnrollmentService != null)
                {
                    try
                    {
                        await _learningPathEnrollmentService.OnCourseCompletedAsync(userId, quiz.CourseId);
                    }
                    catch
                    {
                        // Ignore errors để không ảnh hưởng đến flow chính
                    }
                }
            }
            // Chỉ chuyển sang "Failed" khi đã hết attempts VÀ tất cả đều fail
            else if (hasReachedAttemptLimit && allAttemptsFailed)
            {
                var courseProgress = await _unitOfWork.LearningProgresses
                    .FirstOrDefaultAsync(p => p.UserId == userId && p.CourseId == quiz.CourseId && !p.IsDeleted);
                
                // Tạo LearningProgress nếu chưa có để đảm bảo đồng bộ dữ liệu
                if (courseProgress == null)
                {
                    courseProgress = new Domain.Entities.LearningProgress
                    {
                        UserId = userId,
                        CourseId = quiz.CourseId,
                        ProgressPct = 0,
                        Status = "Failed",
                        LastAccessedAt = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow
                    };
                    await _unitOfWork.LearningProgresses.AddAsync(courseProgress);
                }
                else
                {
                    courseProgress.Status = "Failed";
                    courseProgress.UpdatedAt = DateTime.UtcNow;
                    await _unitOfWork.LearningProgresses.UpdateAsync(courseProgress);
                }

                // Cập nhật Enrollment status để đồng bộ
                var enrollment = await _unitOfWork.Enrollments
                    .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == quiz.CourseId && !e.IsDeleted);
                
                if (enrollment != null)
                {
                    enrollment.Status = "Failed";
                    enrollment.UpdatedAt = DateTime.UtcNow;
                    await _unitOfWork.Enrollments.UpdateAsync(enrollment);
                }
            }

            await _unitOfWork.SaveChangesAsync();
            return await GetQuizAttemptByIdAsync(attemptId, userId);
        }

        public async Task<List<QuizAttemptDto>> GetUserQuizAttemptsAsync(int userId, int? quizId = null)
        {
            var attempts = await _unitOfWork.QuizAttempts.FindAsync(a => a.UserId == userId);
            
            if (quizId.HasValue)
            {
                attempts = attempts.Where(a => a.QuizId == quizId.Value);
            }

            var orderedAttempts = attempts.OrderByDescending(a => a.StartedAt).ToList();

            // Load related data
            foreach (var attempt in orderedAttempts)
            {
                var quizzes = await _unitOfWork.Quizzes.FindAsync(q => q.QuizId == attempt.QuizId);
                attempt.Quiz = quizzes.FirstOrDefault();
                
                var users = await _unitOfWork.Users.FindAsync(u => u.UserId == attempt.UserId);
                attempt.User = users.FirstOrDefault();
            }

            return _mapper.Map<List<QuizAttemptDto>>(orderedAttempts);
        }

        public async Task<QuizAttemptDto?> GetQuizAttemptByIdAsync(int attemptId, int userId)
        {
            var attempts = await _unitOfWork.QuizAttempts.FindAsync(a => a.AttemptId == attemptId && a.UserId == userId);
            var attempt = attempts.FirstOrDefault();
            
            if (attempt == null) return null;

            // Load related data
            var quizzes = await _unitOfWork.Quizzes.FindAsync(q => q.QuizId == attempt.QuizId);
            attempt.Quiz = quizzes.FirstOrDefault();
            
            var users = await _unitOfWork.Users.FindAsync(u => u.UserId == attempt.UserId);
            attempt.User = users.FirstOrDefault();

            var answers = await _unitOfWork.QuizAttemptAnswers.FindAsync(a => a.AttemptId == attemptId);
            attempt.QuizAttemptAnswers = answers.ToList();

            foreach (var answer in attempt.QuizAttemptAnswers)
            {
                var questions = await _unitOfWork.Questions.FindAsync(q => q.QuestionId == answer.QuestionId);
                answer.Question = questions.FirstOrDefault();
                
                if (answer.SelectedOptionId.HasValue)
                {
                    var options = await _unitOfWork.AnswerOptions.FindAsync(o => o.OptionId == answer.SelectedOptionId.Value);
                    answer.SelectedOption = options.FirstOrDefault();
                }
            }

            return _mapper.Map<QuizAttemptDto>(attempt);
        }

        public async Task<QuizSummaryDto?> GetQuizSummaryAsync(int quizId, int userId)
        {
            var quizzes = await _unitOfWork.Quizzes.FindAsync(q => q.QuizId == quizId && !q.IsDeleted);
            var quiz = quizzes.FirstOrDefault();
            
            if (quiz == null) return null;

            // Load related data
            var courses = await _unitOfWork.Courses.FindAsync(c => c.CourseId == quiz.CourseId);
            quiz.Course = courses.FirstOrDefault();
            
            var questions = await _unitOfWork.Questions.FindAsync(q => q.QuizId == quizId && !q.IsDeleted);
            quiz.Questions = questions.ToList();

            var userAttempts = await _unitOfWork.QuizAttempts.FindAsync(a => a.QuizId == quizId && a.UserId == userId);
            var attempts = userAttempts.ToList();

            var bestScore = attempts.Where(a => a.Score.HasValue).Max(a => a.Score);
            var passed = attempts.Any(a => a.Passed == true);
            var canAttempt = attempts.Count < quiz.AttemptLimit;

            return new QuizSummaryDto
            {
                QuizId = quiz.QuizId,
                Title = quiz.Title,
                CourseId = quiz.CourseId,
                CourseName = quiz.Course?.Name ?? "",
                PassScore = quiz.PassScore,
                AttemptLimit = quiz.AttemptLimit,
                TimeLimit = quiz.TimeLimit, // Time limit in minutes, null = no limit
                QuestionCount = quiz.Questions.Count,
                TotalPoints = quiz.Questions.Sum(q => q.Points),
                UserAttemptCount = attempts.Count,
                UserBestScore = bestScore,
                UserPassed = passed,
                CanAttempt = canAttempt
            };
        }

        /// <summary>
        /// Helper method để validate xem quiz có thể được sửa đổi không
        /// Throws InvalidOperationException nếu:
        /// 1. Course đã approved
        /// 2. Đã có submitted attempts
        /// </summary>
        private async Task ValidateQuizCanBeModifiedAsync(int quizId)
        {
            var quizzes = await _unitOfWork.Quizzes.FindAsync(q => q.QuizId == quizId && !q.IsDeleted);
            var quiz = quizzes.FirstOrDefault();
            if (quiz == null) return;

            // Check course status
            var courses = await _unitOfWork.Courses.FindAsync(c => c.CourseId == quiz.CourseId);
            var course = courses.FirstOrDefault();
            
            // Cho phép sửa quiz khi course = "Rejected" (out of date)
            // Logic: Khi Manager reject course do "out of date", quiz cần được sửa để cập nhật nội dung
            // Những người đã enroll vẫn làm được quiz cũ, nhưng quiz mới sẽ áp dụng cho người enroll sau khi course được approve lại
            if (course != null && course.Status == CourseStatuses.Rejected)
            {
                // Course bị reject do out of date → cho phép sửa quiz (bỏ qua validation submitted attempts)
                return;
            }
            
            if (course != null && (course.Status == CourseStatuses.Approved || course.Status == CourseStatuses.Pending))
            {
                var statusText = course.Status == CourseStatuses.Approved ? "has been approved" : "is pending approval";
                throw new InvalidOperationException(
                    $"Cannot modify quiz because the course '{course.Name}' {statusText}. " +
                    "Please reject or change the course status before modifying the quiz."
                );
            }

            // Check submitted attempts (chỉ khi course không phải "Rejected")
            var submittedAttempts = await _unitOfWork.QuizAttempts
                .FindAsync(a => a.QuizId == quizId && a.SubmittedAt.HasValue);
            
            if (submittedAttempts.Any())
            {
                var attemptCount = submittedAttempts.Count();
                throw new InvalidOperationException(
                    $"Cannot modify quiz because {attemptCount} attempt(s) have been submitted. " +
                    "To ensure fairness, quizzes with submitted attempts cannot be modified. " +
                    "If the course is out of date, please reject the course first to allow quiz modification."
                );
            }
        }
    }
}
