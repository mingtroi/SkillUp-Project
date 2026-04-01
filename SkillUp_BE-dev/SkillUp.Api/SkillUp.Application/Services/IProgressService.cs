using SkillUp.Application.DTOs;

namespace SkillUp.Application.Services
{
    public interface IProgressService
    {
        Task<CourseProgressDto> GetCourseProgressAsync(int userId, int courseId);
        Task<CourseProgressDto> UpsertCourseProgressAsync(int userId, int courseId, UpdateCourseProgressRequest request);
        Task<LessonProgressDto> GetLessonProgressAsync(int userId, int lessonId);
        Task<SubLessonProgressDto> GetSubLessonProgressAsync(int userId, int subLessonId);
        Task<LearningProgressSnapshotDto> UpdateSubLessonProgressAsync(int userId, int subLessonId, UpdateSubLessonProgressRequest request);
        Task<LearningPathProgressSummary> GetLearningPathSummaryAsync(int userId, int learningPathId);
    }
}


