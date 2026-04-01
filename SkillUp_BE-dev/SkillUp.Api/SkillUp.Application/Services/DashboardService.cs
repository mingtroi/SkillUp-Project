using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SkillUp.Application.DTOs;
using SkillUp.Application.Interfaces;
using SkillUp.Domain.Entities;

namespace SkillUp.Application.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IConfiguration _configuration;
        private readonly IMapper _mapper;
        private readonly ILogger<DashboardService> _logger;

        public DashboardService(IUnitOfWork unitOfWork, IConfiguration configuration, IMapper mapper, ILogger<DashboardService> logger)
        {
            _unitOfWork = unitOfWork;
            _configuration = configuration;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<StatisticsDashboardDto> GetStatisticsDashboardAsync(int? managerUserId = null)
        {
            try
            {
                _logger.LogInformation("Starting to generate statistics dashboard data for manager {ManagerUserId}", managerUserId);
                var dashboard = new StatisticsDashboardDto();

                // Load tất cả dữ liệu cần thiết một lần
                var allUsers = await _unitOfWork.Users.FindAsync(u => !u.IsDeleted);
                var allRoles = await _unitOfWork.Roles.GetAllAsync();
                var allUserRoles = await _unitOfWork.UserRoles.GetAllAsync();
                var allCourses = await _unitOfWork.Courses.FindAsync(c => !c.IsDeleted);
                
                // Filter learning paths theo manager nếu có managerUserId
                var allLearningPaths = managerUserId.HasValue
                    ? await _unitOfWork.LearningPaths.FindAsync(lp => !lp.IsDeleted && lp.CreatedBy == managerUserId.Value)
                    : await _unitOfWork.LearningPaths.FindAsync(lp => !lp.IsDeleted);
                
                var allEnrollments = await _unitOfWork.Enrollments.FindAsync(e => !e.IsDeleted);
                var allLearningProgresses = await _unitOfWork.LearningProgresses.FindAsync(lp => !lp.IsDeleted);
                
                // Filter learning path enrollments theo learning paths của manager
                var learningPathIds = allLearningPaths.Select(lp => lp.LearningPathId).ToHashSet();
                var allLearningPathEnrollments = await _unitOfWork.LearningPathEnrollments.FindAsync(lpe => 
                    !lpe.IsDeleted && learningPathIds.Contains(lpe.LearningPathId));

                // Tạo dictionary để lookup nhanh - tối ưu: tạo một lần, dùng nhiều lần
                var rolesDict = allRoles.ToDictionary(r => r.RoleId, r => r.Name);
                var userRoleIdsDict = allUserRoles
                    .GroupBy(ur => ur.UserId)
                    .ToDictionary(g => g.Key, g => g.Select(ur => ur.RoleId).ToHashSet());

                // 1. Tổng số Employee (không bao gồm Admin, Manager)
                var employeeRole = allRoles.FirstOrDefault(r => r.Name == "Employee");
                var lecturerRole = allRoles.FirstOrDefault(r => r.Name == "Lecturer");
                var managerRole = allRoles.FirstOrDefault(r => r.Name == "Manager");
                var adminRole = allRoles.FirstOrDefault(r => r.Name == "Admin");

                var managerRoleIds = new HashSet<int>();
                if (managerRole != null) managerRoleIds.Add(managerRole.RoleId);
                if (adminRole != null) managerRoleIds.Add(adminRole.RoleId);

                // Sử dụng dictionary thay vì query lại nhiều lần
                var totalEmployees = allUsers.Count(u =>
                {
                    var userRoleIds = userRoleIdsDict.GetValueOrDefault(u.UserId, new HashSet<int>());
                    return employeeRole != null && userRoleIds.Contains(employeeRole.RoleId) &&
                           !userRoleIds.Any(rid => managerRoleIds.Contains(rid));
                });

                var totalLecturer = allUsers.Count(u =>
                {
                    var userRoleIds = userRoleIdsDict.GetValueOrDefault(u.UserId, new HashSet<int>());
                    return lecturerRole != null && userRoleIds.Contains(lecturerRole.RoleId) &&
                           !userRoleIds.Any(rid => managerRoleIds.Contains(rid));
                });

                dashboard.TotalLecturers = totalLecturer;
                dashboard.TotalEmployees = totalEmployees;
                dashboard.TotalCourses = allCourses.Count();
                dashboard.TotalLearningPaths = allLearningPaths.Count();

                // 2. OverallRate = tổng tất cả course progress của các user cộng vào chia trung bình
                var allProgressValues = allLearningProgresses
                    .Select(lp => lp.ProgressPct)
                    .ToList();

                if (allProgressValues.Any())
                {
                    dashboard.OverallRate = Math.Round(allProgressValues.Average(), 2);
                }
                else
                {
                    dashboard.OverallRate = 0;
                }

                // 2.1. OverallLearningPathCompletionRate = trung bình tất cả learning path progress của các user
                // (chỉ tính các learning paths của manager nếu có managerUserId)
                var allLearningPathProgressValues = allLearningPathEnrollments
                    .Select(lpe => lpe.ProgressPct)
                    .ToList();

                if (allLearningPathProgressValues.Any())
                {
                    dashboard.OverallLearningPathCompletionRate = Math.Round(allLearningPathProgressValues.Average(), 2);
                }
                else
                {
                    dashboard.OverallLearningPathCompletionRate = 0;
                }

                // 3. Biểu đồ tròn - Phân bổ trạng thái khóa học (Approved / Pending / Rejected)
                // Chỉ tính các courses không phải Draft
                //var coursesExcludingDraft = allCourses
                //    .Where(c => c.Status != "Draft")
                //    .ToList();

                //var courseStatusGroups = coursesExcludingDraft
                //    .GroupBy(c => c.Status)
                //    .Select(g => new
                //    {
                //        Status = g.Key,
                //        Count = g.Count()
                //    })
                //    .ToList();

                //// Tính tổng số courses không phải Draft để tính percentage
                //var totalCoursesForStatus = coursesExcludingDraft.Count;
                //var courseStatusDistribution = new List<CourseStatusDistribution>();
                
                //// Đảm bảo có đủ 3 status: Approved, Pending, Rejected
                //var statuses = new[] { "Approved", "Pending", "Rejected" };
                //foreach (var status in statuses)
                //{
                //    var group = courseStatusGroups.FirstOrDefault(g => g.Status == status);
                //    var count = group?.Count ?? 0;
                //    var percentage = totalCoursesForStatus > 0
                //        ? Math.Round((decimal)count / totalCoursesForStatus * 100, 2)
                //        : 0;

                //    courseStatusDistribution.Add(new CourseStatusDistribution
                //    {
                //        Status = status,
                //        Count = count,
                //        Percentage = percentage
                //    });
                //}

                //// Sắp xếp theo count giảm dần
                //dashboard.CourseStatusDistribution = courseStatusDistribution
                //    .OrderByDescending(c => c.Count)
                //    .ToList();

                // 4. Biểu đồ cột - Top 5 khóa học có nhiều enrollment nhất
                var courseEnrollmentGroups = allEnrollments
                    .GroupBy(e => e.CourseId)
                    .Select(g => new
                    {
                        CourseId = g.Key,
                        TotalEnrollments = g.Count()
                    })
                    .OrderByDescending(x => x.TotalEnrollments)
                    .Take(3)
                    .ToList();

                var topCoursesByEnrollment = new List<TopCourseByEnrollment>();
                foreach (var group in courseEnrollmentGroups)
                {
                    var course = allCourses.FirstOrDefault(c => c.CourseId == group.CourseId);
                    if (course != null)
                    {
                        topCoursesByEnrollment.Add(new TopCourseByEnrollment
                {
                    CourseId = course.CourseId,
                    CourseName = course.Name,
                            ImageUrl = course.ImageUrl,
                            TotalEnrollments = group.TotalEnrollments
                        });
                    }
                }

                dashboard.TopCoursesByEnrollment = topCoursesByEnrollment;

                // 5. Biểu đồ cột - Top 5 nhân viên có tiến độ tốt nhất
                // Sử dụng dictionary đã tạo thay vì query lại
                var employeeIds = allUsers
                    .Where(u =>
                    {
                        var userRoleIds = userRoleIdsDict.GetValueOrDefault(u.UserId, new HashSet<int>());
                        return employeeRole != null && userRoleIds.Contains(employeeRole.RoleId) &&
                               !userRoleIds.Any(rid => managerRoleIds.Contains(rid));
                    })
                    .Select(u => u.UserId)
                    .ToHashSet();

                var employeeProgressGroups = allLearningProgresses
                    .Where(lp => employeeIds.Contains(lp.UserId))
                    .GroupBy(lp => lp.UserId)
                    .Select(g => new
                    {
                        UserId = g.Key,
                        AverageProgress = g.Average(lp => lp.ProgressPct)
                    })
                    .OrderByDescending(x => x.AverageProgress)
                    .Take(3)
                    .ToList();

                var topEmployeesByProgress = new List<TopEmployeeByProgress>();
                foreach (var group in employeeProgressGroups)
                {
                    var user = allUsers.FirstOrDefault(u => u.UserId == group.UserId);
                    if (user != null)
                    {
                        topEmployeesByProgress.Add(new TopEmployeeByProgress
                        {
                            UserId = user.UserId,
                            FullName = user.FullName,
                            Email = user.Email,
                            OverallCourseProgress = Math.Round(group.AverageProgress, 2)
                        });
                    }
                }

                dashboard.TopEmployeesByProgress = topEmployeesByProgress;

                // 6. Biểu đồ cột - Top 5 lecturers có nhiều courses nhất
                var lecturerIds = allUsers
                    .Where(u =>
                    {
                        var userRoleIds = userRoleIdsDict.GetValueOrDefault(u.UserId, new HashSet<int>());
                        return lecturerRole != null && userRoleIds.Contains(lecturerRole.RoleId) &&
                               !userRoleIds.Any(rid => managerRoleIds.Contains(rid));
                    })
                    .Select(u => u.UserId)
                    .ToHashSet();

                var lecturerCourseGroups = allCourses
                    .Where(c => lecturerIds.Contains(c.CreatedBy))
                    .GroupBy(c => c.CreatedBy)
                    .Select(g => new
                    {
                        UserId = g.Key,
                        TotalCourses = g.Count()
                    })
                    .OrderByDescending(x => x.TotalCourses)
                    .Take(3)
                    .ToList();

                var topLecturersByCourses = new List<TopLecturerByCourses>();
                foreach (var group in lecturerCourseGroups)
                {
                    var user = allUsers.FirstOrDefault(u => u.UserId == group.UserId);
                    if (user != null)
                    {
                        topLecturersByCourses.Add(new TopLecturerByCourses
                        {
                            UserId = user.UserId,
                            FullName = user.FullName,
                            AvatarUrl = user.AvatarUrl,
                            Email = user.Email,
                            TotalCourses = group.TotalCourses
                        });
                    }
                }

                dashboard.TopLecturersByCourses = topLecturersByCourses;

                // 7. Tỷ lệ approval courses của mỗi lecturer
                var lecturerCourseStats = allCourses
                    .Where(c => lecturerIds.Contains(c.CreatedBy))
                    .GroupBy(c => c.CreatedBy)
                    .Select(g => new
                    {
                        UserId = g.Key,
                        TotalCourses = g.Count(),
                        ApprovedCourses = g.Count(c => c.Status == "Approved")
                    })
                    .ToList();

                var lecturerApprovalRates = new List<LecturerApprovalRate>();
                foreach (var stat in lecturerCourseStats)
                {
                    var user = allUsers.FirstOrDefault(u => u.UserId == stat.UserId);
                    if (user != null)
                    {
                        var approvalRate = stat.TotalCourses > 0
                            ? Math.Round((decimal)stat.ApprovedCourses / stat.TotalCourses * 100, 2)
                            : 0;

                        lecturerApprovalRates.Add(new LecturerApprovalRate
                        {
                            UserId = user.UserId,
                            FullName = user.FullName,
                            Email = user.Email,
                            TotalCourses = stat.TotalCourses,
                            ApprovedCourses = stat.ApprovedCourses,
                            ApprovalRate = approvalRate
                        });
                    }
                }

                // Sắp xếp theo approval rate giảm dần
                dashboard.LecturerApprovalRates = lecturerApprovalRates
                    .OrderByDescending(l => l.ApprovalRate)
                    .ToList();

                // 8. Biểu đồ cột - Top 5 learning paths phổ biến nhất (có nhiều enrollments nhất)
                var topLearningPathGroups = allLearningPathEnrollments
                    .GroupBy(lpe => lpe.LearningPathId)
                    .Select(g => new
                    {
                        LearningPathId = g.Key,
                        TotalEnrollments = g.Count()
                    })
                    .OrderByDescending(x => x.TotalEnrollments)
                    .Take(3)
                    .ToList();

                var topLearningPathsByEnrollment = new List<TopLearningPathByEnrollment>();
                foreach (var group in topLearningPathGroups)
                {
                    var learningPath = allLearningPaths.FirstOrDefault(lp => lp.LearningPathId == group.LearningPathId);
                    if (learningPath != null)
                    {
                        topLearningPathsByEnrollment.Add(new TopLearningPathByEnrollment
                {
                    LearningPathId = learningPath.LearningPathId,
                    LearningPathName = learningPath.Name,
                            TotalEnrollments = group.TotalEnrollments
                        });
                    }
                }

                dashboard.TopLearningPathsByEnrollment = topLearningPathsByEnrollment;

                // 9. Biểu đồ cột - Số người tham gia mới theo từng tháng (12 tháng gần nhất - 1 năm)
                //var monthlyEnrollmentStats = new List<MonthlyEnrollmentStats>();
                //for (int i = 11; i >= 0; i--)
                //{
                //    var month = DateTime.UtcNow.AddMonths(-i);
                //    var startOfMonth = new DateTime(month.Year, month.Month, 1);
                //    var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

                //    // Đếm số enrollment mới trong tháng (dựa vào CreatedAt)
                //    var newEnrollments = allEnrollments.Count(e =>
                //        e.CreatedAt >= startOfMonth && e.CreatedAt <= endOfMonth);

                //    monthlyEnrollmentStats.Add(new MonthlyEnrollmentStats
                //    {
                //        Year = month.Year,
                //        Month = month.Month,
                //        MonthLabel = $"{month.Year}-{month.Month:D2}", // VD: "2024-01"
                //        NewEnrollments = newEnrollments
                //    });
                //}

                //dashboard.MonthlyEnrollmentStats = monthlyEnrollmentStats;

                //// 7. Biểu đồ cột - Số user mới được tạo theo từng tháng (12 tháng gần nhất - 1 năm)
                //var monthlyUserStats = new List<MonthlyUserStats>();
                //for (int i = 11; i >= 0; i--)
                //{
                //    var month = DateTime.UtcNow.AddMonths(-i);
                //    var startOfMonth = new DateTime(month.Year, month.Month, 1);
                //    var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

                //    // Đếm số user mới được tạo trong tháng (dựa vào CreatedAt)
                //    var newUsers = allUsers.Count(u =>
                //        u.CreatedAt >= startOfMonth && u.CreatedAt <= endOfMonth);

                //    monthlyUserStats.Add(new MonthlyUserStats
                //    {
                //        Year = month.Year,
                //        Month = month.Month,
                //        MonthLabel = $"{month.Year}-{month.Month:D2}", // VD: "2024-01"
                //        NewUsers = newUsers
                //    });
                //}

                //dashboard.MonthlyUserStats = monthlyUserStats;

                _logger.LogInformation("Statistics dashboard generated successfully");
                return dashboard;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating statistics dashboard");
                throw;
            }
        }

        public async Task<MonthlyEnrollmentStatsResponse> GetMonthlyEnrollmentStatsAsync(int? year = null)
        {
            try
            {
                _logger.LogInformation("Starting to get monthly enrollment stats for year {Year}", year);
                
                var allEnrollments = await _unitOfWork.Enrollments.FindAsync(e => !e.IsDeleted);
                
                var monthlyEnrollmentStats = new List<MonthlyEnrollmentStats>();
                
                // Nếu có filter năm, chỉ lấy 12 tháng của năm đó
                if (year.HasValue)
                {
                    for (int month = 1; month <= 12; month++)
                    {
                        var startOfMonth = new DateTime(year.Value, month, 1);
                        var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

                        var newEnrollments = allEnrollments.Count(e =>
                            e.CreatedAt >= startOfMonth && e.CreatedAt <= endOfMonth);

                        monthlyEnrollmentStats.Add(new MonthlyEnrollmentStats
                        {
                            Year = year.Value,
                            Month = month,
                            MonthLabel = $"{year.Value}-{month:D2}",
                            NewEnrollments = newEnrollments
                        });
                    }
                }
                else
                {
                    // Không filter năm, lấy 12 tháng gần nhất
                    for (int i = 11; i >= 0; i--)
            {
                var month = DateTime.UtcNow.AddMonths(-i);
                var startOfMonth = new DateTime(month.Year, month.Month, 1);
                var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

                        var newEnrollments = allEnrollments.Count(e =>
                            e.CreatedAt >= startOfMonth && e.CreatedAt <= endOfMonth);

                        monthlyEnrollmentStats.Add(new MonthlyEnrollmentStats
                {
                    Year = month.Year,
                    Month = month.Month,
                            MonthLabel = $"{month.Year}-{month.Month:D2}",
                            NewEnrollments = newEnrollments
                        });
                    }
                }

                return new MonthlyEnrollmentStatsResponse
                {
                    FilterYear = year,
                    MonthlyEnrollmentStats = monthlyEnrollmentStats
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting monthly enrollment stats");
                throw;
            }
        }

        public async Task<MonthlyUserStatsResponse> GetMonthlyUserStatsAsync(int? year = null)
        {
            try
            {
                _logger.LogInformation("Starting to get monthly user stats for year {Year}", year);
                
                var allUsers = await _unitOfWork.Users.FindAsync(u => !u.IsDeleted);
                var allRoles = await _unitOfWork.Roles.GetAllAsync();
                var allUserRoles = await _unitOfWork.UserRoles.GetAllAsync();
                
                // Tạo dictionary để lookup nhanh
                var userRoleIdsDict = allUserRoles
                    .GroupBy(ur => ur.UserId)
                    .ToDictionary(g => g.Key, g => g.Select(ur => ur.RoleId).ToHashSet());
                
                // Lấy các role IDs
                var employeeRole = allRoles.FirstOrDefault(r => r.Name == "Employee");
                var managerRole = allRoles.FirstOrDefault(r => r.Name == "Manager");
                var lecturerRole = allRoles.FirstOrDefault(r => r.Name == "Lecturer");
                var adminRole = allRoles.FirstOrDefault(r => r.Name == "Admin");
                
                var managerRoleIds = new HashSet<int>();
                if (managerRole != null) managerRoleIds.Add(managerRole.RoleId);
                if (adminRole != null) managerRoleIds.Add(adminRole.RoleId);
                
                // Lấy danh sách user IDs có role (Employee, Manager, Lecturer) - loại trừ Admin
                var validUserIds = allUsers
                    .Where(u =>
                    {
                        var userRoleIds = userRoleIdsDict.GetValueOrDefault(u.UserId, new HashSet<int>());
                        // Chỉ lấy users có role Employee, Manager, hoặc Lecturer (không bao gồm Admin)
                        return (employeeRole != null && userRoleIds.Contains(employeeRole.RoleId) &&
                               !userRoleIds.Any(rid => managerRoleIds.Contains(rid))) ||
                               (managerRole != null && userRoleIds.Contains(managerRole.RoleId)) ||
                               (lecturerRole != null && userRoleIds.Contains(lecturerRole.RoleId) &&
                               !userRoleIds.Any(rid => managerRoleIds.Contains(rid)));
                    })
                    .Select(u => u.UserId)
                    .ToHashSet();
                
                var monthlyUserStats = new List<MonthlyUserStats>();
                
                // Nếu có filter năm, chỉ lấy 12 tháng của năm đó
                if (year.HasValue)
                {
                    for (int month = 1; month <= 12; month++)
                    {
                        var startOfMonth = new DateTime(year.Value, month, 1);
                        var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

                        var newUsers = allUsers.Count(u =>
                            validUserIds.Contains(u.UserId) &&
                            u.CreatedAt >= startOfMonth && u.CreatedAt <= endOfMonth);

                        monthlyUserStats.Add(new MonthlyUserStats
                        {
                            Year = year.Value,
                            Month = month,
                            MonthLabel = $"{year.Value}-{month:D2}",
                            NewUsers = newUsers
                        });
                    }
                }
                else
                {
                    // Không filter năm, lấy 12 tháng gần nhất
                    for (int i = 11; i >= 0; i--)
                    {
                        var month = DateTime.UtcNow.AddMonths(-i);
                        var startOfMonth = new DateTime(month.Year, month.Month, 1);
                        var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

                        var newUsers = allUsers.Count(u =>
                            validUserIds.Contains(u.UserId) &&
                            u.CreatedAt >= startOfMonth && u.CreatedAt <= endOfMonth);

                        monthlyUserStats.Add(new MonthlyUserStats
                        {
                            Year = month.Year,
                            Month = month.Month,
                            MonthLabel = $"{month.Year}-{month.Month:D2}",
                            NewUsers = newUsers
                        });
                    }
                }

                return new MonthlyUserStatsResponse
                {
                    FilterYear = year,
                    MonthlyUserStats = monthlyUserStats
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting monthly user stats");
                throw;
            }
        }

        public async Task<CourseTypeDistributionResponse> GetCourseTypeDistributionAsync()
        {
            try
            {
                _logger.LogInformation("Starting to get course type distribution");

                // Load tất cả CourseTypeLookups (active, không deleted) - để hiển thị TẤT CẢ loại
                var allCourseTypeLookups = await _unitOfWork.CourseTypeLookups.FindAsync(ct => !ct.IsDeleted && ct.IsActive);
                
                // Load tất cả courses
                var allCourses = await _unitOfWork.Courses.FindAsync(c => !c.IsDeleted);

                // Tạo dictionary để đếm courses theo CourseType
                // Ưu tiên CourseTypeLookup.Name nếu có CourseTypeId, nếu không thì dùng CourseType string
                var courseTypeCountDict = new Dictionary<string, int>();

                // Tạo dictionary lookup nhanh cho CourseTypeLookup
                var courseTypeLookupDict = allCourseTypeLookups.ToDictionary(ct => ct.CourseTypeId, ct => ct.Name);

                // Đếm courses theo CourseType
                foreach (var course in allCourses)
                {
                    string? typeName = null;

                    // Ưu tiên CourseTypeLookup.Name nếu có CourseTypeId
                    if (course.CourseTypeId.HasValue && courseTypeLookupDict.ContainsKey(course.CourseTypeId.Value))
                    {
                        typeName = courseTypeLookupDict[course.CourseTypeId.Value];
                    }
                    // Nếu không có CourseTypeId hoặc không tìm thấy trong lookup, dùng CourseType string
                    else if (!string.IsNullOrEmpty(course.CourseType))
                    {
                        typeName = course.CourseType;
                    }

                    if (!string.IsNullOrEmpty(typeName))
                    {
                        courseTypeCountDict[typeName] = courseTypeCountDict.GetValueOrDefault(typeName, 0) + 1;
                    }
                }

                // Tính tổng số courses có CourseType
                var totalCoursesWithType = courseTypeCountDict.Values.Sum();

                var courseTypeDistribution = new List<CourseTypeDistribution>();

                // Thêm TẤT CẢ CourseTypeLookups vào distribution (kể cả count = 0)
                foreach (var courseTypeLookup in allCourseTypeLookups.OrderBy(ct => ct.DisplayOrder).ThenBy(ct => ct.Name))
                {
                    var count = courseTypeCountDict.GetValueOrDefault(courseTypeLookup.Name, 0);
                    var percentage = totalCoursesWithType > 0
                        ? Math.Round((decimal)count / totalCoursesWithType * 100, 2)
                        : 0;

                    courseTypeDistribution.Add(new CourseTypeDistribution
                    {
                        CourseType = courseTypeLookup.Name,
                        Count = count,
                        Percentage = percentage
                    });
                }

                // Thêm các CourseType string không có trong CourseTypeLookup (nếu có)
                var lookupNames = allCourseTypeLookups.Select(ct => ct.Name).ToHashSet();
                var stringOnlyTypes = courseTypeCountDict
                    .Where(kvp => !lookupNames.Contains(kvp.Key))
                    .ToList();

                foreach (var kvp in stringOnlyTypes.OrderBy(x => x.Key))
                {
                    var percentage = totalCoursesWithType > 0
                        ? Math.Round((decimal)kvp.Value / totalCoursesWithType * 100, 2)
                        : 0;

                    courseTypeDistribution.Add(new CourseTypeDistribution
                    {
                        CourseType = kvp.Key,
                        Count = kvp.Value,
                        Percentage = percentage
                    });
                }

                _logger.LogInformation("Course type distribution generated successfully: {TypeCount} types", courseTypeDistribution.Count);

                return new CourseTypeDistributionResponse
                {
                    CourseTypeDistribution = courseTypeDistribution
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting course type distribution");
                throw;
            }
        }

        public async Task<CourseStatusDistributionResponse> GetCourseStatusDistributionAsync()
        {
            try
            {
                _logger.LogInformation("Starting to get course status distribution");

                // Chỉ load courses - tối ưu cho API riêng
                var allCourses = await _unitOfWork.Courses.FindAsync(c => !c.IsDeleted);

                // Biểu đồ tròn - Phân bổ trạng thái khóa học (Approved / Pending / Rejected)
                // Chỉ tính các courses không phải Draft
                var coursesExcludingDraft = allCourses
                    .Where(c => c.Status != "Draft")
                    .ToList();

                var courseStatusGroups = coursesExcludingDraft
                    .GroupBy(c => c.Status)
                    .Select(g => new
                    {
                        Status = g.Key,
                        Count = g.Count()
                    })
                    .ToList();

                // Tính tổng số courses không phải Draft để tính percentage
                var totalCoursesForStatus = coursesExcludingDraft.Count;
                var courseStatusDistribution = new List<CourseStatusDistribution>();
                
                // Đảm bảo có đủ 3 status: Approved, Pending, Rejected
                var statuses = new[] { "Approved", "Pending", "Rejected" };
                foreach (var status in statuses)
                {
                    var group = courseStatusGroups.FirstOrDefault(g => g.Status == status);
                    var count = group?.Count ?? 0;
                    var percentage = totalCoursesForStatus > 0
                        ? Math.Round((decimal)count / totalCoursesForStatus * 100, 2)
                        : 0;

                    courseStatusDistribution.Add(new CourseStatusDistribution
                    {
                        Status = status,
                        Count = count,
                        Percentage = percentage
                    });
                }

                // Sắp xếp theo count giảm dần
                courseStatusDistribution = courseStatusDistribution
                    .OrderByDescending(c => c.Count)
                    .ToList();

                _logger.LogInformation("Course status distribution generated successfully: {StatusCount} statuses", courseStatusDistribution.Count);

                return new CourseStatusDistributionResponse
                {
                    CourseStatusDistribution = courseStatusDistribution
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting course status distribution");
                throw;
            }
        }

        public async Task<DashBoardAdminDto> GetDashBoardAdminAsync(int? year = null)
        {
            try
            {
                _logger.LogInformation("Starting to generate admin dashboard data for year {Year}", year);

                // Load tất cả dữ liệu cần thiết
                //var allUsers = await _unitOfWork.Users.FindAsync(u => !u.IsDeleted && u.Active == true);
                var allUsers = await _unitOfWork.Users.FindAsync(u => !u.IsDeleted);
                var allRoles = await _unitOfWork.Roles.GetAllAsync();
                var allUserRoles = await _unitOfWork.UserRoles.GetAllAsync();

                // Tạo dictionary để lookup nhanh
                var rolesDict = allRoles.ToDictionary(r => r.RoleId, r => r.Name);
                var userRoleIdsDict = allUserRoles
                    .GroupBy(ur => ur.UserId)
                    .ToDictionary(g => g.Key, g => g.Select(ur => ur.RoleId).ToHashSet());

                // Lấy các role IDs
                var employeeRole = allRoles.FirstOrDefault(r => r.Name == "Employee");
                var managerRole = allRoles.FirstOrDefault(r => r.Name == "Manager");
                var lecturerRole = allRoles.FirstOrDefault(r => r.Name == "Lecturer");
                var adminRole = allRoles.FirstOrDefault(r => r.Name == "Admin");

                var managerRoleIds = new HashSet<int>();
                if (managerRole != null) managerRoleIds.Add(managerRole.RoleId);
                if (adminRole != null) managerRoleIds.Add(adminRole.RoleId);

                // 1. Tính tổng số user (không bị xóa)
                var totalUser = allUsers.Count();

                // 2. Tính tổng số Employee (không bao gồm Admin, Manager)
                var totalEmployee = allUsers.Count(u =>
                {
                    var userRoleIds = userRoleIdsDict.GetValueOrDefault(u.UserId, new HashSet<int>());
                    return employeeRole != null && userRoleIds.Contains(employeeRole.RoleId) &&
                           !userRoleIds.Any(rid => managerRoleIds.Contains(rid));
                });

                // 3. Tính tổng số Manager (bao gồm cả Admin vì Admin cũng có thể là Manager)
                var totalManager = allUsers.Count(u =>
                {
                    var userRoleIds = userRoleIdsDict.GetValueOrDefault(u.UserId, new HashSet<int>());
                    return managerRole != null && userRoleIds.Contains(managerRole.RoleId);
                });

                // 4. Tính tổng số Lecturer (không bao gồm Admin, Manager)
                var totalLecturer = allUsers.Count(u =>
                {
                    var userRoleIds = userRoleIdsDict.GetValueOrDefault(u.UserId, new HashSet<int>());
                    return lecturerRole != null && userRoleIds.Contains(lecturerRole.RoleId) &&
                           !userRoleIds.Any(rid => managerRoleIds.Contains(rid));
                });

                // 5. Tính biểu đồ theo tháng (12 tháng gần nhất)
                var monthNames = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
                var totalEmployeeChart = new List<DashBoardAdminChartDto>();
                var totalManagerChart = new List<DashBoardAdminChartDto>();
                var totalLecturerChart = new List<DashBoardAdminChartDto>();

                // Lấy danh sách user IDs theo role
                var employeeUserIds = allUsers
                    .Where(u =>
                    {
                        var userRoleIds = userRoleIdsDict.GetValueOrDefault(u.UserId, new HashSet<int>());
                        return employeeRole != null && userRoleIds.Contains(employeeRole.RoleId) &&
                               !userRoleIds.Any(rid => managerRoleIds.Contains(rid));
                    })
                    .Select(u => u.UserId)
                    .ToHashSet();

                var managerUserIds = allUsers
                    .Where(u =>
                    {
                        var userRoleIds = userRoleIdsDict.GetValueOrDefault(u.UserId, new HashSet<int>());
                        return managerRole != null && userRoleIds.Contains(managerRole.RoleId);
                    })
                    .Select(u => u.UserId)
                    .ToHashSet();

                var lecturerUserIds = allUsers
                    .Where(u =>
                    {
                        var userRoleIds = userRoleIdsDict.GetValueOrDefault(u.UserId, new HashSet<int>());
                        return lecturerRole != null && userRoleIds.Contains(lecturerRole.RoleId) &&
                               !userRoleIds.Any(rid => managerRoleIds.Contains(rid));
                    })
                    .Select(u => u.UserId)
                    .ToHashSet();

                // Tính số lượng user mới theo từng tháng
                // Nếu có filter năm, chỉ lấy 12 tháng của năm đó
                if (year.HasValue)
                {
                    for (int month = 1; month <= 12; month++)
                    {
                        var startOfMonth = new DateTime(year.Value, month, 1);
                        var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

                        // Đếm số Employee mới trong tháng
                        var employeeCount = allUsers.Count(u =>
                            employeeUserIds.Contains(u.UserId) &&
                            u.CreatedAt >= startOfMonth && u.CreatedAt <= endOfMonth);

                        // Đếm số Manager mới trong tháng
                        var managerCount = allUsers.Count(u =>
                            managerUserIds.Contains(u.UserId) &&
                            u.CreatedAt >= startOfMonth && u.CreatedAt <= endOfMonth);

                        // Đếm số Lecturer mới trong tháng
                        var lecturerCount = allUsers.Count(u =>
                            lecturerUserIds.Contains(u.UserId) &&
                            u.CreatedAt >= startOfMonth && u.CreatedAt <= endOfMonth);

                        totalEmployeeChart.Add(new DashBoardAdminChartDto
                        {
                            Month = monthNames[month - 1],
                            Count = employeeCount
                        });

                        totalManagerChart.Add(new DashBoardAdminChartDto
                        {
                            Month = monthNames[month - 1],
                            Count = managerCount
                        });

                        totalLecturerChart.Add(new DashBoardAdminChartDto
                        {
                            Month = monthNames[month - 1],
                            Count = lecturerCount
                        });
                    }
                }
                else
                {
                    // Không filter năm, lấy 12 tháng gần nhất
                    for (int i = 11; i >= 0; i--)
                    {
                        var month = DateTime.UtcNow.AddMonths(-i);
                        var startOfMonth = new DateTime(month.Year, month.Month, 1);
                        var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

                        // Đếm số Employee mới trong tháng
                        var employeeCount = allUsers.Count(u =>
                            employeeUserIds.Contains(u.UserId) &&
                            u.CreatedAt >= startOfMonth && u.CreatedAt <= endOfMonth);

                        // Đếm số Manager mới trong tháng
                        var managerCount = allUsers.Count(u =>
                            managerUserIds.Contains(u.UserId) &&
                            u.CreatedAt >= startOfMonth && u.CreatedAt <= endOfMonth);

                        // Đếm số Lecturer mới trong tháng
                        var lecturerCount = allUsers.Count(u =>
                            lecturerUserIds.Contains(u.UserId) &&
                            u.CreatedAt >= startOfMonth && u.CreatedAt <= endOfMonth);

                        totalEmployeeChart.Add(new DashBoardAdminChartDto
                        {
                            Month = monthNames[month.Month - 1],
                            Count = employeeCount
                        });

                        totalManagerChart.Add(new DashBoardAdminChartDto
                        {
                            Month = monthNames[month.Month - 1],
                            Count = managerCount
                        });

                        totalLecturerChart.Add(new DashBoardAdminChartDto
                        {
                            Month = monthNames[month.Month - 1],
                            Count = lecturerCount
                        });
                    }
                }

                var dashboard = new DashBoardAdminDto
                {
                    TotalUser = totalUser,
                    TotalEmployee = totalEmployee,
                    TotalManager = totalManager,
                    TotalLecturer = totalLecturer,
                    TotalEmployeeChart = totalEmployeeChart,
                    TotalManagerChart = totalManagerChart,
                    TotalLecturerChart = totalLecturerChart
                };

                _logger.LogInformation("Admin dashboard generated successfully: {TotalUser} users, {TotalEmployee} employees, {TotalManager} managers, {TotalLecturer} lecturers",
                    totalUser, totalEmployee, totalManager, totalLecturer);

                return dashboard;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating admin dashboard");
                throw;
            }
        }
    }
}
