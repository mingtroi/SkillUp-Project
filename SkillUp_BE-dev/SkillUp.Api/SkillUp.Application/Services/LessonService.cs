using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SkillUp.Application.Interfaces;
using SkillUp.Application.DTOs;
using SkillUp.Domain.Entities;
using AutoMapper;
using CloudinaryDotNet.Actions;

namespace SkillUp.Application.Services
{
    public class LessonService : ILessonService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<LessonService> _logger;
        private readonly IMapper _mapper;
        private readonly ICloudinaryService _cloudinaryService;

        public LessonService(IUnitOfWork unitOfWork, ILogger<LessonService> logger, IMapper mapper, ICloudinaryService cloudinaryService)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _mapper = mapper;
            _cloudinaryService = cloudinaryService;
        }

        // tìm kiếm idlesson của service
        public async Task<LessonDto?> GetLessonByIdAsync(int lessonId)
        {
            // load ra cái lesson cần tìm kiếm
            var lesson = await _unitOfWork.Lessons.GetByIdAsync(lessonId);
            if (lesson == null || lesson.IsDeleted) return null;

            // Load ra cả sub-lessons của lesson mà đang tìm kiếm
            var subLessons = await _unitOfWork.SubLessons.FindAsync(sl => sl.LessonId == lessonId && !sl.IsDeleted);
            var lessonDto = _mapper.Map<LessonDto>(lesson);
            lessonDto.SubLessons = subLessons
                .OrderBy(sl => sl.OrderIndex)
                .Select(sl => _mapper.Map<SubLessonDto>(sl))
                .ToList();

            // Tính tổng thời gian của tất cả sublessons (giây) - tính trực tiếp từ entity
            lessonDto.TotalDuration = subLessons.Sum(sl => sl.Duration);

            return lessonDto;
        }

        public async Task<IEnumerable<LessonDto>> GetLessonsByCourseIdAsync(int courseId)
        {
            var lessons = await _unitOfWork.Lessons.FindAsync(l => l.CourseId == courseId && !l.IsDeleted);
            var lessonDtos = new List<LessonDto>();

            foreach (var lesson in lessons.OrderBy(l => l.OrderIndex))
            {
                var lessonDto = _mapper.Map<LessonDto>(lesson);
                
                // Load sub-lessons for each lesson
                var subLessons = await _unitOfWork.SubLessons.FindAsync(sl => sl.LessonId == lesson.LessonId && !sl.IsDeleted);
                lessonDto.SubLessons = subLessons
                    .OrderBy(sl => sl.OrderIndex)
                    .Select(sl => _mapper.Map<SubLessonDto>(sl))
                    .ToList();

                // Tính tổng thời gian của tất cả sublessons (giây) - tính trực tiếp từ entity
                lessonDto.TotalDuration = subLessons.Sum(sl => sl.Duration);

                lessonDtos.Add(lessonDto);
            }

            return lessonDtos;
        }

        // service update chỉ dành cho lesson (không bao gồm sub-lessons)
        // tương tự course thì cai này cũng chỉ update những field được phép và cx vẫn truyền id và dto vào
        public async Task<LessonDto> UpdateLessonAsync(int lessonId, UpdateLessonDto dto)
        {
            //truyền id vào để biết update lesson nào
            var lesson = await _unitOfWork.Lessons.GetByIdAsync(lessonId);
            //kiểm tra xem lesson có tồn tại hay không
            if (lesson == null || lesson.IsDeleted)
                throw new InvalidOperationException("Lesson Not Exist");

            // Validate order index uniqueness within the same course (chỉ khi OrderIndex được truyền vào)
            // cái reorder này hơi ngu nên không dùng và truyền vào
            // nên cái này sẽ không dùng, thay bằng cái api riêng là cái reorder lessons ( patch )
            if (dto.OrderIndex.HasValue && dto.OrderIndex.Value != lesson.OrderIndex)
            {
                var sameOrder = await _unitOfWork.Lessons.FindAsync(l => l.CourseId == lesson.CourseId && l.OrderIndex == dto.OrderIndex.Value && !l.IsDeleted);
                if (sameOrder.Any())
                    throw new InvalidOperationException($"Đã tồn tại bài học với thứ tự {dto.OrderIndex.Value} trong khóa học này");
            }


            // Chỉ cập nhật Title nếu có giá trị, nếu null hoặc empty thì giữ nguyên
            if (!string.IsNullOrWhiteSpace(dto.Title))
            {
                lesson.Title = dto.Title.Trim();
            }
            // Chỉ cập nhật Description nếu có giá trị, nếu null hoặc empty thì giữ nguyên
            // nhưng vì FE đang bắt buộc phải nhập trường description nên sẽ không bao giờ là null hoặc empty
            lesson.Description = string.IsNullOrWhiteSpace(dto.Description) ? lesson.Description : dto.Description.Trim();



            // đang khong cho lesson truyền file nên sẽ không xữ lý ở đây
            // Xử lý Url: nếu là empty string thì xóa, nếu có giá trị thì cập nhật, nếu null thì giữ nguyên
            if (dto.Url != null)
            {
                lesson.Url = string.IsNullOrWhiteSpace(dto.Url) ? null : dto.Url.Trim();
            }
            
            // Xử lý PublicId: nếu là empty string thì xóa, nếu có giá trị thì cập nhật, nếu null thì giữ nguyên
            if (dto.PublicId != null)
            {
                lesson.PublicId = string.IsNullOrWhiteSpace(dto.PublicId) ? null : dto.PublicId.Trim();
            }
            ////////////////////////////////

            //phần này cũng gần như là không dùng vì đã có api reorder riêng
            // Chỉ cập nhật OrderIndex nếu có giá trị, nếu không thì giữ nguyên giá trị hiện tại
            if (dto.OrderIndex.HasValue)
            {
                lesson.OrderIndex = dto.OrderIndex.Value;
            }
            ///////
            ///
            /// Cập nhật thời gian cập nhật
            lesson.UpdatedAt = DateTime.UtcNow;

            ///UPdate lại cái lesson
            await _unitOfWork.Lessons.UpdateAsync(lesson);
            //update xong rồi thì save changes lại 
            await _unitOfWork.SaveChangesAsync();

            return _mapper.Map<LessonDto>(lesson);
        }

        //hàm xóa lesson
        public async Task DeleteLessonAsync(int lessonId)
        {
            // truyền id sang để biết xóa lesson nào
            var lesson = await _unitOfWork.Lessons.GetByIdAsync(lessonId);
            if (lesson == null || lesson.IsDeleted)
                return;

            // 1. Load tất cả sub-lessons của lesson này
            var subLessons = await _unitOfWork.SubLessons
                .FindAsync(sl => sl.LessonId == lessonId && !sl.IsDeleted);

            // 2. Xóa mềm tất cả sub-lessons
            foreach (var subLesson in subLessons)
            {
                // Xóa file trên Cloudinary nếu có
                if (!string.IsNullOrWhiteSpace(subLesson.PublicId))
                {
                    await _cloudinaryService.DeleteFileAsync(subLesson.PublicId, ResourceType.Video);
                }

                // Soft delete sub-lesson
                subLesson.IsDeleted = true;
                subLesson.UpdatedAt = DateTime.UtcNow;
                await _unitOfWork.SubLessons.UpdateAsync(subLesson);
            }

            // 3. Xóa file lesson trên Cloudinary
            if (!string.IsNullOrWhiteSpace(lesson.PublicId))
            {
                await _cloudinaryService.DeleteFileAsync(lesson.PublicId);
            }

            // 4. Soft delete lesson
            lesson.IsDeleted = true;
            lesson.UpdatedAt = DateTime.UtcNow;
            // sau khi thay đổi trạng thái xong thì update lại lesson
            await _unitOfWork.Lessons.UpdateAsync(lesson);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<LessonDto> UpdateLessonFileAsync(int lessonId, string url, string publicId)
        {
            var lesson = await _unitOfWork.Lessons.GetByIdAsync(lessonId);
            if (lesson == null || lesson.IsDeleted)
                throw new InvalidOperationException("Lesson không tồn tại");

            lesson.Url = url;
            lesson.PublicId = publicId;
            lesson.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.Lessons.UpdateAsync(lesson);
            await _unitOfWork.SaveChangesAsync();

            return _mapper.Map<LessonDto>(lesson);
        }
        //service được dùng để sắp xếp lại thứ tự các lessons trong một course
        public async Task<bool> ReorderLessonsAsync(ReorderLessonsDto dto)
        {
            await _unitOfWork.BeginTransactionAsync();
            try
            {
                // kiểm tra xem course có tồn tại không
                var course = await _unitOfWork.Courses.GetByIdAsync(dto.CourseId);
                if (course == null || course.IsDeleted)
                    throw new InvalidOperationException("Khóa học không tồn tại");

                // Validate input
                if (dto.Lessons == null || !dto.Lessons.Any())
                    throw new InvalidOperationException("Danh sách lessons không được để trống");

                // Validate không có OrderIndex trùng lặp
                var orderIndices = dto.Lessons.Select(l => l.OrderIndex).ToList();
                if (orderIndices.Count != orderIndices.Distinct().Count())
                    throw new InvalidOperationException("OrderIndex không được trùng lặp");

                // Validate tất cả lessons tồn tại và thuộc course
                var lessonIds = dto.Lessons.Select(l => l.LessonId).ToList();
                var existingLessons = await _unitOfWork.Lessons.FindAsync(l => 
                    lessonIds.Contains(l.LessonId) && 
                    l.CourseId == dto.CourseId && 
                    !l.IsDeleted);

                if (existingLessons.Count() != lessonIds.Count)
                    throw new InvalidOperationException("Một hoặc nhiều lesson không tồn tại hoặc không thuộc khóa học này");

                // Lấy tất cả lessons trong course để xử lý
                var lessons = await _unitOfWork.Lessons.FindAsync(l =>
                        l.CourseId == dto.CourseId &&
                        !l.IsDeleted
                    );

                var allLessonsInCourse = lessons.ToList();


                // đoạn này sẽ tách làm 2 nhóm, 1 nhóm sẽ là đổi chỗ, 1 sẽ khôn đổi chỗ
                // Kiểm tra xem OrderIndex mới có conflict với lessons không được cập nhật không
                var updatedLessonIds = lessonIds.ToHashSet();// đây là cái sẽ lưu lại 2 cái sẽ đổi chỗ
                var otherLessons = allLessonsInCourse.Where(l => !updatedLessonIds.Contains(l.LessonId)).ToList();// đây là phần sẽ lưu các vị trí sẽ không đổi chỗ
                
                // sử dụng vòng lặp để kiểm tra xem 2 chỗ vừa đổi có bị trùng với các vị trí khác không?
                foreach (var lessonOrderItem in dto.Lessons)
                {
                    // Kiểm tra OrderIndex mới có trùng với lessons khác không được cập nhật không

                    var conflictLesson = otherLessons.FirstOrDefault(l => l.OrderIndex == lessonOrderItem.OrderIndex);
                    if (conflictLesson != null)
                    {
                        throw new InvalidOperationException(
                            $"OrderIndex {lessonOrderItem.OrderIndex} đã được sử dụng bởi lesson '{conflictLesson.Title}' (ID: {conflictLesson.LessonId}). " +
                            "Vui lòng gửi tất cả lessons để reorder hoặc chọn OrderIndex khác.");
                    }
                }

                // Bước 1: Đặt OrderIndex của các lessons được cập nhật thành giá trị tạm thời (âm) để tránh conflict khi swap
                // Sử dụng giá trị âm lớn để đảm bảo không trùng với OrderIndex thực tế
                int tempOffset = -1000000;
                foreach (var lesson in existingLessons)
                {
                    lesson.OrderIndex = tempOffset--;
                    lesson.UpdatedAt = DateTime.UtcNow;
                    await _unitOfWork.Lessons.UpdateAsync(lesson);
                }
                
                // Save để commit các giá trị tạm thời
                await _unitOfWork.SaveChangesAsync();

                // Bước 2: Cập nhật OrderIndex mới cho các lessons được chỉ định
                foreach (var lessonOrderItem in dto.Lessons)
                {
                    var lesson = existingLessons.FirstOrDefault(l => l.LessonId == lessonOrderItem.LessonId);
                    if (lesson != null)
                    {
                        lesson.OrderIndex = lessonOrderItem.OrderIndex;
                        lesson.UpdatedAt = DateTime.UtcNow;
                        await _unitOfWork.Lessons.UpdateAsync(lesson);
                    }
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
