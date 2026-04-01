using SkillUp.Application.DTOs;
using SkillUp.Application.Interfaces;
using SkillUp.Domain.Entities;

namespace SkillUp.Application.Services
{
    public class RoleService : IRoleService
    {
        private readonly IUnitOfWork _unitOfWork;

        public RoleService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<RoleDto>> GetAllRolesAsync()
        {
            var roles = await _unitOfWork.Roles.GetAllAsync();
            return roles.Select(MapToRoleDto);
        }

        public async Task<RoleDto?> GetRoleByIdAsync(int id)
        {
            var role = await _unitOfWork.Roles.GetByIdAsync(id);
            if (role == null) return null;

            return MapToRoleDto(role);
        }

        public async Task<RoleDto> CreateRoleAsync(CreateRoleDto createRoleDto)
        {
            var role = new Role
            {
                Name = createRoleDto.Name,
                Description = createRoleDto.Description,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Roles.AddAsync(role);
            await _unitOfWork.SaveChangesAsync();

            return MapToRoleDto(role);
        }

        public async Task<RoleDto?> UpdateRoleAsync(int id, UpdateRoleDto updateRoleDto)
        {
            var role = await _unitOfWork.Roles.GetByIdAsync(id);
            if (role == null) return null;

            role.Name = updateRoleDto.Name;
            role.Description = updateRoleDto.Description;
            role.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.Roles.UpdateAsync(role);
            await _unitOfWork.SaveChangesAsync();

            return MapToRoleDto(role);
        }

        public async Task<bool> DeleteRoleAsync(int id)
        {
            var role = await _unitOfWork.Roles.GetByIdAsync(id);
            if (role == null) return false;

            role.IsDeleted = true;
            role.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Roles.UpdateAsync(role);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<bool> RoleExistsAsync(int id)
        {
            return await _unitOfWork.Roles.ExistsAsync(r => r.RoleId == id && !r.IsDeleted);
        }

        private static RoleDto MapToRoleDto(Role role)
        {
            return new RoleDto
            {
                RoleId = role.RoleId,
                Name = role.Name,
                Description = role.Description,
                CreatedAt = role.CreatedAt
            };
        }
    }
}
