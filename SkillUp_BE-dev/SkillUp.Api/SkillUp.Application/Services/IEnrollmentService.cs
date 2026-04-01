using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SkillUp.Application.DTOs;

namespace SkillUp.Application.Services
{
    public interface IEnrollmentService
    {
        //Task<IEnumerable<EnrollmentDto>> GetAllAsync();
        //Task<EnrollmentDto?> GetByIdAsync(int id);
        //Task<EnrollmentDto> CreateAsync(CreateEnrollmentDto dto);
        //Task<EnrollmentDto?> UpdateProgressAsync(int id, UpdateEnrollmentDto dto);
        //Task<bool> DeleteAsync(int id);

        Task<IEnumerable<EnrollmentDto>> GetAllEnrollmentAsync();
        Task<EnrollmentDto?> GetEnrollmentByIdAsync(int id);
        Task<EnrollmentDto> CreateEnrollmentAsync(CreateEnrollmentDto dto);
        Task<EnrollmentDto?> UpdateEnrollmentProgressAsync(int id, UpdateEnrollmentDto dto);
        Task<bool> DeleteEnrollmentAsync(int id);
        Task<IEnumerable<UserEnrolledCourseDto>> GetEnrollmentsByUserIdAsync(int userId);

    }
}
