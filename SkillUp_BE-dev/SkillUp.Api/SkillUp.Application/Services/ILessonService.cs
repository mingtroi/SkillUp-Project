using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SkillUp.Application.DTOs;

namespace SkillUp.Application.Services
{
    public interface ILessonService
    {
        Task<LessonDto> UpdateLessonAsync(int lessonId, UpdateLessonDto dto);
        Task DeleteLessonAsync(int lessonId);
        Task<LessonDto?> GetLessonByIdAsync(int lessonId);
        Task<IEnumerable<LessonDto>> GetLessonsByCourseIdAsync(int courseId);
        Task<LessonDto> UpdateLessonFileAsync(int lessonId, string url, string publicId);
        Task<bool> ReorderLessonsAsync(ReorderLessonsDto dto);
    }
}
