using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SkillUp.Application.Interfaces;
using SkillUp.Application.DTOs;
using SkillUp.Domain.Entities;
using AutoMapper;
using CloudinaryDotNet.Actions;

namespace SkillUp.Application.Services
{
    public class SubLessonService : ISubLessonService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<SubLessonService> _logger;
        private readonly IMapper _mapper;
        private readonly ICloudinaryService _cloudinaryService;

        public SubLessonService(IUnitOfWork unitOfWork, ILogger<SubLessonService> logger, IMapper mapper, ICloudinaryService cloudinaryService)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _mapper = mapper;
            _cloudinaryService = cloudinaryService;
        }

        //hàm tìm sublesson theo id của sublesson id
        public async Task<SubLessonDto?> GetSubLessonByIdAsync(int subLessonId)
        {
            // Tìm kiếm sublesson 
            var subLesson = await _unitOfWork.SubLessons.GetByIdAsync(subLessonId);
            if (subLesson == null || subLesson.IsDeleted) return null;

            return _mapper.Map<SubLessonDto>(subLesson);
        }

        public async Task<IEnumerable<SubLessonDto>> GetSubLessonsByLessonIdAsync(int lessonId)
        {
            var subLessons = await _unitOfWork.SubLessons.FindAsync(sl => sl.LessonId == lessonId && !sl.IsDeleted);
            return subLessons
                .OrderBy(sl => sl.OrderIndex)
                .Select(sl => _mapper.Map<SubLessonDto>(sl))
                .ToList();
        }

        // service tạo sublesson
        public async Task<SubLessonDto> CreateSubLessonAsync(CreateSubLessonDto dto)
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(dto.Title))
                throw new InvalidOperationException("Tiêu đề sub-lesson không được để trống");

            if (dto.CreatedBy == null)
                throw new InvalidOperationException("Thiếu thông tin người tạo");

            // Check if lesson exists
            var lesson = await _unitOfWork.Lessons.GetByIdAsync(dto.LessonId);
            if (lesson == null || lesson.IsDeleted)
                throw new InvalidOperationException("Lesson không tồn tại");

            // Check if user exists
            var user = await _unitOfWork.Users.GetByIdAsync(dto.CreatedBy.Value);
            if (user == null || user.IsDeleted)
                throw new InvalidOperationException("Người tạo không tồn tại");

            // Tự động tính OrderIndex: lấy OrderIndex lớn nhất + 1
            var existingSubLessons = await _unitOfWork.SubLessons.FindAsync(sl => sl.LessonId == dto.LessonId && !sl.IsDeleted);
            var maxOrderIndex = existingSubLessons.Any() ? existingSubLessons.Max(sl => sl.OrderIndex) : -1;
            var nextOrderIndex = maxOrderIndex + 1;

            //tạo sublesson ( sẽ luôn cho cái sublesson là video )
            var subLesson = new SubLesson
            {
                LessonId = dto.LessonId,
                Title = dto.Title.Trim(),
                Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
                ContentUrl = string.IsNullOrWhiteSpace(dto.ContentUrl) ? null : dto.ContentUrl.Trim(),
                ContentType = "Video", // Mặc định là Video
                Duration = dto.Duration >= 0 ? dto.Duration : 0, // Lấy từ DTO, mặc định là 0 nếu không có
                OrderIndex = nextOrderIndex,
                CreatedBy = dto.CreatedBy.Value,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.SubLessons.AddAsync(subLesson);
            await _unitOfWork.SaveChangesAsync();

            return _mapper.Map<SubLessonDto>(subLesson);
        }

        //service update Sublesson
        public async Task<SubLessonDto> UpdateSubLessonAsync(int subLessonId, UpdateSubLessonDto dto)
        {
            // truyền sublessonid vào để check
            var subLesson = await _unitOfWork.SubLessons.GetByIdAsync(subLessonId);
            if (subLesson == null || subLesson.IsDeleted)
                throw new InvalidOperationException("SubLesson không tồn tại");

            // Validate order index uniqueness within the same lesson
            if (dto.OrderIndex != subLesson.OrderIndex)
            {
                var sameOrder = await _unitOfWork.SubLessons.FindAsync(sl => sl.LessonId == subLesson.LessonId && sl.OrderIndex == dto.OrderIndex && !sl.IsDeleted);
                if (sameOrder.Any())
                    throw new InvalidOperationException($"Đã tồn tại sub-lesson với thứ tự {dto.OrderIndex} trong lesson này");
            }

            // cập nhật lại thông tin của cái sublesson
            subLesson.Title = dto.Title?.Trim() ?? subLesson.Title;
            subLesson.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
            subLesson.Duration = dto.Duration;
            subLesson.OrderIndex = dto.OrderIndex;
            subLesson.ContentType = dto.ContentType?.Trim() ?? subLesson.ContentType;
            if (dto.FileSizeBytes.HasValue && dto.FileSizeBytes.Value >= 0)
            {
                subLesson.FileSizeBytes = dto.FileSizeBytes.Value;
            }
            
            if (!string.IsNullOrWhiteSpace(dto.ContentUrl))
            {
                subLesson.ContentUrl = dto.ContentUrl.Trim();
            }
            if (!string.IsNullOrWhiteSpace(dto.PublicId))
            {
                subLesson.PublicId = dto.PublicId.Trim();
            }
            
            subLesson.UpdatedAt = DateTime.UtcNow;


            await _unitOfWork.SubLessons.UpdateAsync(subLesson); //update lại trong db
            await _unitOfWork.SaveChangesAsync();// save changed lại

            return _mapper.Map<SubLessonDto>(subLesson);
        }

        //service xóa sublesson
        public async Task DeleteSubLessonAsync(int subLessonId)
        {
            //truyền id vào để tìm kiếm
            var subLesson = await _unitOfWork.SubLessons.GetByIdAsync(subLessonId);
            if (subLesson == null || subLesson.IsDeleted)
                return; // noop

            // Xóa file trên Cloudinary nếu có PublicId
            if (!string.IsNullOrWhiteSpace(subLesson.PublicId))
            {
                try
                {
                    _logger.LogInformation("Deleting file from Cloudinary: {PublicId} for sub-lesson {SubLessonId}", subLesson.PublicId, subLessonId);
                    // Sub-lesson thường là video, nên chỉ định ResourceType.Video
                    var deleted = await _cloudinaryService.DeleteFileAsync(subLesson.PublicId, ResourceType.Video);
                    
                    // Nếu không thành công, thử xóa với ResourceType.Auto
                    if (!deleted)
                    {
                        _logger.LogInformation("Failed to delete with ResourceType.Video, trying with ResourceType.Auto for sub-lesson {SubLessonId}", subLessonId);
                        deleted = await _cloudinaryService.DeleteFileAsync(subLesson.PublicId, null);
                    }
                    
                    if (deleted)
                    {
                        _logger.LogInformation("Successfully deleted file {PublicId} from Cloudinary", subLesson.PublicId);
                    }
                    else
                    {
                        _logger.LogWarning("Failed to delete file {PublicId} from Cloudinary, but continuing with sub-lesson deletion", subLesson.PublicId);
                    }
                }
                catch (Exception ex)
                {
                    // Log lỗi nhưng vẫn tiếp tục xóa sub-lesson trong database
                    _logger.LogError(ex, "Error deleting file {PublicId} from Cloudinary for sub-lesson {SubLessonId}, but continuing with sub-lesson deletion", subLesson.PublicId, subLessonId);
                }
            }

            // Soft delete sub-lesson trong database
            subLesson.IsDeleted = true;
            subLesson.UpdatedAt = DateTime.UtcNow;

            // update các cái sublesson( chuyển mỗi status về thành true)
            await _unitOfWork.SubLessons.UpdateAsync(subLesson);
            await _unitOfWork.SaveChangesAsync();
            
            _logger.LogInformation("SubLesson {SubLessonId} has been deleted", subLessonId);
        }

        public async Task<SubLessonDto> UpdateSubLessonFileAsync(int subLessonId, string url, string publicId, int? duration = null, long? fileSizeBytes = null)
        {
            var subLesson = await _unitOfWork.SubLessons.GetByIdAsync(subLessonId);
            if (subLesson == null || subLesson.IsDeleted)
                throw new InvalidOperationException("SubLesson không tồn tại");

            subLesson.ContentUrl = url;
            subLesson.PublicId = publicId;
            if (fileSizeBytes.HasValue && fileSizeBytes.Value >= 0)
            {
                subLesson.FileSizeBytes = fileSizeBytes.Value;
            }
            
            // Cập nhật Duration nếu có (từ video metadata)
            if (duration.HasValue && duration.Value > 0)
            {
                subLesson.Duration = duration.Value;
            }
            
            subLesson.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SubLessons.UpdateAsync(subLesson);
            await _unitOfWork.SaveChangesAsync();

            return _mapper.Map<SubLessonDto>(subLesson);
        }

        public async Task<bool> ReorderSubLessonsAsync(ReorderSubLessonsDto dto)
        {
            await _unitOfWork.BeginTransactionAsync();
            try
            {
                var lesson = await _unitOfWork.Lessons.GetByIdAsync(dto.LessonId);
                if (lesson == null || lesson.IsDeleted)
                    throw new InvalidOperationException("Lesson không tồn tại");

                if (dto.SubLessons == null || !dto.SubLessons.Any())
                    throw new InvalidOperationException("Danh sách sub-lessons không được để trống");

                var orderIndices = dto.SubLessons.Select(sl => sl.OrderIndex).ToList();
                if (orderIndices.Count != orderIndices.Distinct().Count())
                    throw new InvalidOperationException("OrderIndex không được trùng lặp");

                var subLessonIds = dto.SubLessons.Select(sl => sl.SubLessonId).ToList();
                var existingSubLessons = (await _unitOfWork.SubLessons.FindAsync(sl =>
                        subLessonIds.Contains(sl.Id) &&
                        sl.LessonId == dto.LessonId &&
                        !sl.IsDeleted))
                    .ToList();

                if (existingSubLessons.Count != subLessonIds.Count)
                    throw new InvalidOperationException("Một hoặc nhiều sub-lesson không tồn tại hoặc không thuộc lesson này");

                var allSubLessons = (await _unitOfWork.SubLessons.FindAsync(sl =>
                        sl.LessonId == dto.LessonId &&
                        !sl.IsDeleted))
                    .ToList();

                var updatedIds = subLessonIds.ToHashSet();
                var otherSubLessons = allSubLessons
                    .Where(sl => !updatedIds.Contains(sl.Id))
                    .ToList();

                foreach (var item in dto.SubLessons)
                {
                    var conflict = otherSubLessons.FirstOrDefault(sl => sl.OrderIndex == item.OrderIndex);
                    if (conflict != null)
                    {
                        throw new InvalidOperationException(
                            $"OrderIndex {item.OrderIndex} đã được sử dụng bởi sub-lesson '{conflict.Title}' (ID: {conflict.Id}). " +
                            "Vui lòng gửi toàn bộ danh sách để reorder hoặc chọn OrderIndex khác.");
                    }
                }

                int tempOffset = -1_000_000;
                foreach (var subLesson in existingSubLessons)
                {
                    subLesson.OrderIndex = tempOffset--;
                    subLesson.UpdatedAt = DateTime.UtcNow;
                    await _unitOfWork.SubLessons.UpdateAsync(subLesson);
                }

                await _unitOfWork.SaveChangesAsync();

                foreach (var item in dto.SubLessons)
                {
                    var subLesson = existingSubLessons.First(sl => sl.Id == item.SubLessonId);
                    subLesson.OrderIndex = item.OrderIndex;
                    subLesson.UpdatedAt = DateTime.UtcNow;
                    await _unitOfWork.SubLessons.UpdateAsync(subLesson);
                }

                await _unitOfWork.SaveChangesAsync();
                await _unitOfWork.CommitTransactionAsync();
                return true;
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }
    }
}

