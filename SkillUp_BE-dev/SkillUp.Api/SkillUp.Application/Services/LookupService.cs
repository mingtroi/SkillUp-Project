using Microsoft.EntityFrameworkCore;
using SkillUp.Application.DTOs;
using SkillUp.Application.Interfaces;
using SkillUp.Domain.Entities;

namespace SkillUp.Application.Services
{
    public class LookupService : ILookupService
    {
        private readonly IUnitOfWork _unitOfWork;

        public LookupService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }
        // CourseType Lookup Methods
        // lấy hết tất cả các trường dữ liệu trong CourseTypeLookup
        public async Task<IEnumerable<CourseTypeLookupDto>> GetCourseTypesAsync(bool includeInactive = false)
        {
            //tạo query để lấy dữ liệu từ CourseTypeLookups
            var query = _unitOfWork.CourseTypeLookups
                .GetQueryable()
                .Where(ct => !ct.IsDeleted);
            // nếu includeInactive = false thì chỉ lấy các mục active
            if (!includeInactive)
            {
                query = query.Where(ct => ct.IsActive);
            }

            // sắp xếp theo id và Name
            var items = await query
                .OrderBy(ct => ct.CourseTypeId)
                .ThenBy(ct => ct.Name)
                .ToListAsync();

            return items.Select(MapCourseType);
        }

        public async Task<CourseTypeLookupDto?> GetCourseTypeByIdAsync(int id)
        {
            var entity = await _unitOfWork.CourseTypeLookups.GetByIdAsync(id);
            return entity == null || entity.IsDeleted ? null : MapCourseType(entity);
        }

        //service dùng để tạo ra 1 cái course mới
        public async Task<CourseTypeLookupDto> CreateCourseTypeAsync(CreateCourseTypeLookupDto dto)
        {
            //validate name được nhập vào
            var name = dto.Name?.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidOperationException("Tên CourseType không được để trống");
            }

            // query, check xem cái tên của course đấy đã tồn tại hay không
            var exists = await _unitOfWork.CourseTypeLookups
                .ExistsAsync(ct => !ct.IsDeleted && ct.Name == name);
            if (exists)
            {
                throw new InvalidOperationException("CourseType đã tồn tại");
            }

            // tạo ra các cái course mới
            var entity = new CourseTypeLookup
            {
                Name = name,
                Description = dto.Description?.Trim(),
                DisplayOrder = dto.DisplayOrder,
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            // add vào db
            await _unitOfWork.CourseTypeLookups.AddAsync(entity);
            //save changed
            await _unitOfWork.SaveChangesAsync();

            return MapCourseType(entity);
        }

        // hàm cập nhật CourseType
        public async Task<CourseTypeLookupDto?> UpdateCourseTypeAsync(int id, UpdateCourseTypeLookupDto dto)
        {
            // truyền id của CourseType cần cập nhật và dto chứa dữ liệu mới
            var entity = await _unitOfWork.CourseTypeLookups.GetByIdAsync(id);
            if (entity == null || entity.IsDeleted)
            {
                return null;
            }

            // lấy tên mới từ dto và kiểm tra hợp lệ
            var name = dto.Name?.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidOperationException("Tên CourseType không được để trống");
            }

            // kiểm tra xem tên mới đã tồn tại trong các CourseType khác chưa
            var exists = await _unitOfWork.CourseTypeLookups
                .ExistsAsync(ct => ct.CourseTypeId != id && !ct.IsDeleted && ct.Name == name);
            //cón tồn tại thì ném lỗi
            if (exists)
            {
                throw new InvalidOperationException("CourseType đã tồn tại");
            }

            // cập nhật các trường dữ liệu
            entity.Name = name;
            entity.Description = dto.Description?.Trim();
            entity.DisplayOrder = dto.DisplayOrder;
            entity.IsActive = dto.IsActive;
            entity.UpdatedAt = DateTime.UtcNow;

            // lưu thay đổi vào database
            await _unitOfWork.CourseTypeLookups.UpdateAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            return MapCourseType(entity);
        }

        //service xóa mềm
        public async Task<bool> SoftDeleteCourseTypeAsync(int id)
        {
            //query, truyền id của course vào để tìm, check xem cái course đấy có tồn tại không
            var entity = await _unitOfWork.CourseTypeLookups.GetByIdAsync(id);

            //query, tìm kiếm các cái course đang sử dụng course type đó
            var coursetype = (await _unitOfWork.Courses.GetAllAsync())
                .FirstOrDefault(c => c.CourseTypeId == id);
            if(coursetype != null)
            {
                // Tồn tại Course đang dùng CourseType → không được xóa
                return false;
            }

            if (entity == null || entity.IsDeleted)
            {
                return false;
            }

            //update lai cái IsDeleted thành true
            entity.IsDeleted = true;
            entity.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.CourseTypeLookups.UpdateAsync(entity);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<CourseTypeLookupDto?> ToggleCourseTypeActiveAsync(int id, bool isActive)
        {
            //truyền id của cái coursetype vào để lấy entity cần cập nhật
            var entity = await _unitOfWork.CourseTypeLookups.GetByIdAsync(id);
            //chéck nếu entity không tồn tại hoặc đã bị xóa mềm
            if (entity == null || entity.IsDeleted)
            {
                return null;
            }

            // cập nhật trạng thái isActive, 
            entity.IsActive = isActive;
            entity.UpdatedAt = DateTime.UtcNow;
            // lưu thay đổi vào database
            await _unitOfWork.CourseTypeLookups.UpdateAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            return MapCourseType(entity);
        }

        // UserLevel Lookup Methods
        // truyền vào includeInactive = false để mặc định chỉ lấy các mục active
        // giống hệt CourseType nhưng thay CourseTypeLookup thành UserLevelLookup
        public async Task<IEnumerable<UserLevelLookupDto>> GetUserLevelsAsync(bool includeInactive = false)
        {
            // tạo query để lấy dữ liệu từ UserLevelLookups
            var query = _unitOfWork.UserLevelLookups
                .GetQueryable()
                .Where(l => !l.IsDeleted);

            // nếu includeInactive = false thì chỉ lấy các mục active
            if (!includeInactive)
            {
                query = query.Where(l => l.IsActive);
            }

            // sắp xếp theo DisplayOrder và Name
            var items = await query
                .OrderBy(l => l.LevelId)
                .ThenBy(l => l.Name)
                .ToListAsync();

            return items.Select(MapUserLevel);
        }

        public async Task<UserLevelLookupDto?> GetUserLevelByIdAsync(int id)
        {
            var entity = await _unitOfWork.UserLevelLookups.GetByIdAsync(id);
            return entity == null || entity.IsDeleted ? null : MapUserLevel(entity);
        }

        // service dùng để tạo ra 1 cái UserLevel mới, cũng tương tự như CourseType
        public async Task<UserLevelLookupDto> CreateUserLevelAsync(CreateUserLevelLookupDto dto)
        {
            // kiểm tra tên được nhập vào
            var name = dto.Name?.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidOperationException("Tên Level không được để trống");
            }
            // check xem cái tên của level đấy đã tồn tại hay không
            var exists = await _unitOfWork.UserLevelLookups
                .ExistsAsync(l => !l.IsDeleted && l.Name == name);
            if (exists)
            {
                throw new InvalidOperationException("Level đã tồn tại");
            }
            // tạo ra các cái level mới
            var entity = new UserLevelLookup
            {
                Name = name,
                Description = dto.Description?.Trim(),
                DisplayOrder = dto.DisplayOrder,
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow
            };
            // add vào db
            await _unitOfWork.UserLevelLookups.AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            return MapUserLevel(entity);
        }

        public async Task<UserLevelLookupDto?> UpdateUserLevelAsync(int id, UpdateUserLevelLookupDto dto)
        {
            var entity = await _unitOfWork.UserLevelLookups.GetByIdAsync(id);
            if (entity == null || entity.IsDeleted)
            {
                return null;
            }

            var name = dto.Name?.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidOperationException("Tên Level không được để trống");
            }

            var exists = await _unitOfWork.UserLevelLookups
                .ExistsAsync(l => l.LevelId != id && !l.IsDeleted && l.Name == name);
            if (exists)
            {
                throw new InvalidOperationException("Level đã tồn tại");
            }

            entity.Name = name;
            entity.Description = dto.Description?.Trim();
            entity.DisplayOrder = dto.DisplayOrder;
            entity.IsActive = dto.IsActive;
            entity.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.UserLevelLookups.UpdateAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            return MapUserLevel(entity);
        }

        public async Task<bool> SoftDeleteUserLevelAsync(int id)
        {
            var entity = await _unitOfWork.UserLevelLookups.GetByIdAsync(id);
            // Check xem có User nào đang dùng LevelId này không
            var user = (await _unitOfWork.Users.GetAllAsync())
                .FirstOrDefault(u => u.LevelId == id);

            if (user != null)
            {
                // Tồn tại User đang dùng Level → không được xóa
                return false;
            }

            if (entity == null || entity.IsDeleted)
            {
                return false;
            }

            entity.IsDeleted = true;
            entity.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.UserLevelLookups.UpdateAsync(entity);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        // thay đổi trạng thái kích hoạt của UserLevelLookup
        public async Task<UserLevelLookupDto?> ToggleUserLevelActiveAsync(int id, bool isActive)
        {
            //cũng truyền id của UserLevelLookup cần cập nhật
            var entity = await _unitOfWork.UserLevelLookups.GetByIdAsync(id);
            if (entity == null || entity.IsDeleted)
            {
                return null;
            }

            // cập nhật trạng thái isActive
            entity.IsActive = isActive;
            entity.UpdatedAt = DateTime.UtcNow;
            // lưu thay đổi vào database
            await _unitOfWork.UserLevelLookups.UpdateAsync(entity);
            //save changes cái thay đổi vào db
            await _unitOfWork.SaveChangesAsync();

            return MapUserLevel(entity);
        }

        private static CourseTypeLookupDto MapCourseType(CourseTypeLookup entity) => new()
        {
            CourseTypeId = entity.CourseTypeId,
            Name = entity.Name,
            Description = entity.Description,
            DisplayOrder = entity.DisplayOrder,
            IsActive = entity.IsActive
        };

        private static UserLevelLookupDto MapUserLevel(UserLevelLookup entity) => new()
        {
            LevelId = entity.LevelId,
            Name = entity.Name,
            Description = entity.Description,
            DisplayOrder = entity.DisplayOrder,
            IsActive = entity.IsActive
        };
    }
}

