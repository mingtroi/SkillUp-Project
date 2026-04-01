using SkillUp.Application.DTOs;

namespace SkillUp.Application.Services
{
    public interface ISubLessonService
    {
        Task<SubLessonDto?> GetSubLessonByIdAsync(int subLessonId);
        Task<IEnumerable<SubLessonDto>> GetSubLessonsByLessonIdAsync(int lessonId);
        Task<SubLessonDto> CreateSubLessonAsync(CreateSubLessonDto dto);
        Task<SubLessonDto> UpdateSubLessonAsync(int subLessonId, UpdateSubLessonDto dto);
        Task DeleteSubLessonAsync(int subLessonId);
        Task<SubLessonDto> UpdateSubLessonFileAsync(int subLessonId, string url, string publicId, int? duration = null, long? fileSizeBytes = null);
        Task<bool> ReorderSubLessonsAsync(ReorderSubLessonsDto dto);
    }
}

