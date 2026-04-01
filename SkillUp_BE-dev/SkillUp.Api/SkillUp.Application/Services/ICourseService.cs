using System;
using SkillUp.Application.DTOs;

namespace SkillUp.Application.Services
{
    public interface ICourseService
    {
        Task<IEnumerable<CourseForManagementDto>> GetAllCoursesForManagerAsync();
        Task<IEnumerable<CourseDto>> GetAllCoursesAsync();
        Task<CourseDto?> GetCourseByIdAsync(int id, int? userId = null);
        Task<CourseDto> CreateCourseAsync(CreateCourseDto dto);
        Task<CourseDto?> UpdateCourseAsync(int id, UpdateCourseDto dto);
        Task<bool> DeleteCourseAsync(int id);
        Task<IEnumerable<LessonDto>> GetLessonsByCourseAsync(int courseId);
        Task<LessonDto> CreateLessonAsync(CreateLessonDto dto);
        Task<IEnumerable<CourseDto>> GetCoursesByCreatorAsync(int creatorUserId);
        Task<IEnumerable<CourseDto>> GetCoursesByUserEnrollmentAsync(int userId);
        Task<IEnumerable<MyEnrolledCourseDto>> GetMyEnrolledCoursesAsync(int userId);
        Task<PagedResult<LecturerCourseDto>> GetLecturerCoursesAsync(int lecturerId, int pageNumber = 1, int pageSize = 10, string? searchTerm = null);
        Task<IEnumerable<UserCourseViewDto>> GetUserCoursesViewAsync(int? userId = null);
        Task<CourseDto?> SubmitCourseAsync(int courseId, int lecturerId);
        Task<IEnumerable<LecturerCourseApproved>> GetApprovedCoursesByLecturerAsync(int lecturerId);
        Task<IEnumerable<EmployeeCourseEnrolled>> EmployeeCourseEnrolledForManagerAsync(int EmployeeId);

    }
}
