using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.DTOs;
using SkillUp.Application.Services;
using AutoMapper;
using System.Security.Claims;
using SkillUp.Application.Interfaces;
using SkillUp.Domain.Entities;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using MiniExcelLibs;
using SkillUp.Api.Models;

namespace SkillUp.Api.Controllers
{
    /// <summary>
    /// User Management
    /// APIs for managing users and user roles
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Tags("User Management")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly ICloudinaryService _cloudinaryService;
        private readonly ILogger<UsersController> _logger;
        private readonly IMapper _mapper;
        private readonly IUnitOfWork _uow;

        public UsersController(IUserService userService, ICloudinaryService cloudinaryService, ILogger<UsersController> logger, IMapper mapper, IUnitOfWork uow)
        {
            _userService = userService;
            _cloudinaryService = cloudinaryService;
            _logger = logger;
            _mapper = mapper;
            _uow = uow;
        }

        /// <summary>
        /// Get current user profile
        /// </summary>
        [HttpGet("me")]
        [Microsoft.AspNetCore.Authorization.Authorize]
        [ProducesResponseType(typeof(UserResponse), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<UserResponse>> GetMe()
        {
            var email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue(JwtRegisteredClaimNames.Email);
            if (string.IsNullOrEmpty(email)) return Unauthorized();

            var user = (await _uow.Users.FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted));
            if (user == null) return NotFound();

            var response = await MapUserToResponse(user);
            return Ok(response);
        }

        /// <summary>
        /// Get paginated users
        /// </summary>
        [HttpGet]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(PagedResult<UserResponse>), 200)]
        public async Task<ActionResult<PagedResult<UserResponse>>> GetUsers([FromQuery] string? q, [FromQuery] string? search, [FromQuery] string? role, [FromQuery] bool? active, [FromQuery] string? sortBy = "level", [FromQuery] string? sortOrder = "asc", [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (page <= 0) page = 1; if (pageSize <= 0) pageSize = 20;

            try
            {
                // Base query
                var all = await _uow.Users.GetAllAsync();
                var filtered = all.Where(u => !u.IsDeleted);

                // Filter by keyword (prioritize search over q for consistency with Manager API)
                var searchTerm = !string.IsNullOrWhiteSpace(search) ? search : q;
                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    var term = searchTerm.Trim().ToLowerInvariant();
                    filtered = filtered.Where(u => 
                        (u.FullName ?? "").ToLower().Contains(term) || 
                        (u.Email ?? "").ToLower().Contains(term) ||
                        (u.Phone ?? "").ToLower().Contains(term) ||
                        (u.Location ?? "").ToLower().Contains(term) ||
                        (u.Level ?? "").ToLower().Contains(term));
                }
                if (active.HasValue)
                {
                    filtered = filtered.Where(u => u.Active == active.Value);
                }
                if (!string.IsNullOrWhiteSpace(role))
                {
                    // Filter by role name
                    var usersWithRole = new HashSet<int>();
                    var urs = await _uow.UserRoles.GetAllAsync();
                    var roles = await _uow.Roles.GetAllAsync();
                    var roleIds = roles.Where(r => string.Equals(r.Name, role, StringComparison.OrdinalIgnoreCase)).Select(r => r.RoleId).ToHashSet();
                    foreach (var ur in urs)
                    {
                        if (roleIds.Contains(ur.RoleId)) usersWithRole.Add(ur.UserId);
                    }
                    filtered = filtered.Where(u => usersWithRole.Contains(u.UserId));
                }

                // Sort by level
                var levelLookups = await _uow.UserLevelLookups.GetAllAsync();
                var levelOrderDict = levelLookups
                    .Where(l => !l.IsDeleted)
                    .ToDictionary(l => l.LevelId, l => l.DisplayOrder);

                var isDescending = sortOrder?.ToLower() == "desc";
                if (sortBy?.ToLower() == "level")
                {
                    filtered = isDescending
                        ? filtered.OrderByDescending(u => u.LevelId.HasValue && levelOrderDict.ContainsKey(u.LevelId.Value) 
                            ? levelOrderDict[u.LevelId.Value] 
                            : int.MaxValue)
                            .ThenByDescending(u => u.Level ?? "")
                        : filtered.OrderBy(u => u.LevelId.HasValue && levelOrderDict.ContainsKey(u.LevelId.Value) 
                            ? levelOrderDict[u.LevelId.Value] 
                            : int.MaxValue)
                            .ThenBy(u => u.Level ?? "");
                }

                var total = filtered.Count();
                var items = filtered
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                var responses = new List<UserResponse>();
                foreach (var u in items)
                {
                    responses.Add(await MapUserToResponse(u));
                }

                return Ok(new PagedResult<UserResponse>
                {
                    Total = total,
                    Items = responses,
                    Page = page,
                    PageSize = pageSize
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting users with filters");
                return StatusCode(500, "Internal server error");
            }
        }
        ///// <summary>
        ///// Get active users for manager (with filters + pagination)
        ///// </summary>
        //[HttpGet("manager")]
        //[Authorize(Roles = "Manager")]
        //[ProducesResponseType(typeof(PagedResult<UserDto>), 200)]
        //public async Task<ActionResult<PagedResult<UserDto>>> GetActiveUsersForManager(
        //    [FromQuery] string? q,
        //    [FromQuery] string? role,
        //    [FromQuery] bool? active,
        //    [FromQuery] int page = 1,
        //    [FromQuery] int pageSize = 20)
        //{
        //    if (page <= 0) page = 1;
        //    if (pageSize <= 0) pageSize = 20;

        //    try
        //    {
        //        // Lấy danh sách user active cho manager
        //        var users = await _userService.GetActiveUsersAsyncForManager();

        //        if (users == null)
        //            users = new List<UserDto>();

        //        // ======================
        //        //   PHẦN FILTER
        //        // ======================

        //        // Filter by keyword (q)
        //        if (!string.IsNullOrWhiteSpace(q))
        //        {
        //            var keyword = q.Trim().ToLower();

        //            users = users.Where(u =>
        //                (u.FullName ?? "").ToLower().Contains(keyword) ||
        //                (u.Email ?? "").ToLower().Contains(keyword) ||
        //                (u.Phone ?? "").ToLower().Contains(keyword) ||
        //                (u.Location ?? "").ToLower().Contains(keyword) ||
        //                (u.Level ?? "").ToLower().Contains(keyword)
        //            ).ToList();
        //        }

        //        // Filter by active
        //        if (active.HasValue)
        //        {
        //            users = users.Where(u => u.Active == active.Value).ToList();
        //        }

        //        // Filter by role
        //        if (!string.IsNullOrWhiteSpace(role))
        //        {
        //            var roleLower = role.Trim().ToLower();
        //            users = users.Where(u =>
        //                u.Roles != null && u.Roles.Any(r => r.ToLower() == roleLower)
        //            ).ToList();
        //        }

        //        // ======================
        //        //   PHẦN PHÂN TRANG
        //        // ======================

        //        var total = users.Count();

        //        var pagedItems = users
        //            .Skip((page - 1) * pageSize)
        //            .Take(pageSize)
        //            .ToList();

        //        return Ok(new PagedResult<UserDto>
        //        {
        //            Total = total,
        //            Items = pagedItems,
        //            Page = page,
        //            PageSize = pageSize
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error getting manager users");
        //        return StatusCode(500, "Internal server error");
        //    }
        //}

        /// <summary>
        /// Get employees for manager (ID, Name, Email, Level, Role, Status, Total Course Enroll)
        /// </summary>
        [HttpGet("manager/employees")]
        [Authorize(Roles = "Manager")]
        [ProducesResponseType(typeof(PagedResult<EmployeeForManagerDto>), 200)]
        public async Task<ActionResult<PagedResult<EmployeeForManagerDto>>> GetEmployeesForManager(
            [FromQuery] string? q,
            [FromQuery] string? search, // New search parameter (prioritized over q)
            [FromQuery] bool? active,
            [FromQuery] string? sortBy = "level",
            [FromQuery] string? sortOrder = "asc",
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            if (page <= 0) page = 1;
            if (pageSize <= 0) pageSize = 20;

            try
            {
                // Lấy tất cả users có role Employee (không phải Manager/Admin)
                var allUsers = await _uow.Users.GetAllAsync();
                var allUserRoles = await _uow.UserRoles.GetAllAsync();
                var allRoles = await _uow.Roles.GetAllAsync();
                
                var employeeRole = allRoles.FirstOrDefault(r => r.RoleId == 4);
                var managerRole = allRoles.FirstOrDefault(r => r.Name == "Manager");
                var adminRole = allRoles.FirstOrDefault(r => r.Name == "Admin");
                
                if (employeeRole == null)
                {
                    return Ok(new PagedResult<EmployeeForManagerDto>
                    {
                        Total = 0,
                        Items = new List<EmployeeForManagerDto>(),
                        Page = page,
                        PageSize = pageSize
                    });
                }

                var managerRoleIds = new HashSet<int>();
                if (managerRole != null) managerRoleIds.Add(managerRole.RoleId);
                if (adminRole != null) managerRoleIds.Add(adminRole.RoleId);

                var employees = allUsers
                    .Where(u => !u.IsDeleted)
                    .Where(u =>
                    {
                        var userRoleIds = allUserRoles
                            .Where(ur => ur.UserId == u.UserId)
                            .Select(ur => ur.RoleId)
                            .ToHashSet();
                        return userRoleIds.Contains(employeeRole.RoleId) && 
                               !userRoleIds.Any(rid => managerRoleIds.Contains(rid));
                    })
                    .ToList();

                // Filter by keyword (prioritize search over q)
                var searchTerm = !string.IsNullOrWhiteSpace(search) ? search : q;
                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    var keyword = searchTerm.Trim().ToLower();
                    employees = employees.Where(u =>
                        (u.FullName ?? "").ToLower().Contains(keyword) ||
                        (u.Email ?? "").ToLower().Contains(keyword) ||
                        (u.Level ?? "").ToLower().Contains(keyword)
                    ).ToList();
                }

                // Filter by active
                if (active.HasValue)
                {
                    employees = employees.Where(u => u.Active == active.Value).ToList();
                }

                // Sort by level
                var levelLookups = await _uow.UserLevelLookups.GetAllAsync();
                var levelOrderDict = levelLookups
                    .Where(l => !l.IsDeleted)
                    .ToDictionary(l => l.LevelId, l => l.DisplayOrder);

                var isDescending = sortOrder?.ToLower() == "desc";
                if (sortBy?.ToLower() == "level")
                {
                    employees = isDescending
                        ? employees.OrderByDescending(u => u.LevelId.HasValue && levelOrderDict.ContainsKey(u.LevelId.Value) 
                            ? levelOrderDict[u.LevelId.Value] 
                            : int.MaxValue)
                            .ThenByDescending(u => u.Level ?? "")
                            .ToList()
                        : employees.OrderBy(u => u.LevelId.HasValue && levelOrderDict.ContainsKey(u.LevelId.Value) 
                            ? levelOrderDict[u.LevelId.Value] 
                            : int.MaxValue)
                            .ThenBy(u => u.Level ?? "")
                            .ToList();
                }

                // Map to DTO and calculate enrollments
                var allEnrollments = await _uow.Enrollments.GetAllAsync();
                var allLearningProgresses = await _uow.LearningProgresses.GetAllAsync();
                var roleDict = allRoles.ToDictionary(r => r.RoleId, r => r.Name);
                
                var employeeDtos = new List<EmployeeForManagerDto>();
                foreach (var user in employees)
                {
                    var enrollments = allEnrollments
                        .Where(e => e.UserId == user.UserId && !e.IsDeleted)
                        .ToList();
                    var totalEnroll = enrollments.Count();

                    // Tính trung bình phần trăm progress của tất cả courses đã enroll
                    decimal allCourseProgress = 0;
                    if (totalEnroll > 0)
                    {
                        // Lấy danh sách CourseId đã enroll
                        var enrolledCourseIds = enrollments.Select(e => e.CourseId).ToHashSet();
                        
                        // Lấy progress của các courses đã enroll (nếu chưa có progress thì coi là 0%)
                        var enrolledProgresses = allLearningProgresses
                            .Where(lp => lp.UserId == user.UserId && 
                                        !lp.IsDeleted && 
                                        enrolledCourseIds.Contains(lp.CourseId))
                            .ToList();
                        
                        // Tạo dictionary để lookup nhanh
                        // Xử lý duplicate: nếu có nhiều progress cho cùng CourseId, lấy record mới nhất (UpdatedAt hoặc CreatedAt)
                        var progressDict = enrolledProgresses
                            .GroupBy(lp => lp.CourseId)
                            .ToDictionary(
                                g => g.Key, 
                                g => g.OrderByDescending(lp => lp.UpdatedAt ?? lp.CreatedAt).First().ProgressPct
                            );
                        
                        // Tính tổng progress: nếu course đã enroll nhưng chưa có progress thì = 0%
                        decimal totalProgress = 0;
                        foreach (var enrollment in enrollments)
                        {
                            if (progressDict.TryGetValue(enrollment.CourseId, out var progressPct))
                            {
                                totalProgress += progressPct;
                            }
                            else
                            {
                                // Chưa có progress = 0%
                                totalProgress += 0;
                            }
                        }
                        
                        // Tính trung bình cộng
                        allCourseProgress = Math.Round(totalProgress / totalEnroll, 2);
                    }

                    var userRoleIds = allUserRoles
                        .Where(ur => ur.UserId == user.UserId)
                        .Select(ur => ur.RoleId)
                        .Where(rid => roleDict.ContainsKey(rid))
                        .Select(rid => roleDict[rid])
                        .ToList();

                    employeeDtos.Add(new EmployeeForManagerDto
                    {
                        UserId = user.UserId,
                        Name = user.FullName,
                        Email = user.Email,
                        LevelId = user.LevelId,
                        Level = user.Level,
                        Role = string.Join(", ", userRoleIds),
                        AvatarUrl = user.AvatarUrl,
                        Status = user.Active,
                        TotalCourseEnroll = totalEnroll,
                        AllCourseProgress = allCourseProgress
                    });
                }

                var total = employeeDtos.Count;
                var pagedItems = employeeDtos
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                return Ok(new PagedResult<EmployeeForManagerDto>
                {
                    Total = total,
                    Items = pagedItems,
                    Page = page,
                    PageSize = pageSize
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting employees for manager");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get lecturers for manager (ID, Name, Email, Status, Total Course Create)
        /// </summary>
        [HttpGet("manager/lecturers")]
        [Authorize(Roles = "Manager")]
        [ProducesResponseType(typeof(PagedResult<LecturerForManagerDto>), 200)]
        public async Task<ActionResult<PagedResult<LecturerForManagerDto>>> GetLecturersForManager(
            [FromQuery] string? q,
            [FromQuery] string? search, // New search parameter (prioritized over q)
            [FromQuery] bool? active,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            if (page <= 0) page = 1;
            if (pageSize <= 0) pageSize = 20;

            try
            {
                // Lấy tất cả users có role Lecturer
                var allUsers = await _uow.Users.GetAllAsync();
                var allUserRoles = await _uow.UserRoles.GetAllAsync();
                var allRoles = await _uow.Roles.GetAllAsync();
                
                var lecturerRole = allRoles.FirstOrDefault(r => r.RoleId == 3);
                
                if (lecturerRole == null)
                {
                    return Ok(new PagedResult<LecturerForManagerDto>
                    {
                        Total = 0,
                        Items = new List<LecturerForManagerDto>(),
                        Page = page,
                        PageSize = pageSize
                    });
                }

                var lecturers = allUsers
                    .Where(u => !u.IsDeleted)
                    .Where(u =>
                    {
                        var userRoleIds = allUserRoles
                            .Where(ur => ur.UserId == u.UserId)
                            .Select(ur => ur.RoleId)
                            .ToHashSet();
                        return userRoleIds.Contains(lecturerRole.RoleId);
                    })
                    .ToList();

                // Filter by keyword (prioritize search over q)
                var searchTerm = !string.IsNullOrWhiteSpace(search) ? search : q;
                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    var keyword = searchTerm.Trim().ToLower();
                    lecturers = lecturers.Where(u =>
                        (u.FullName ?? "").ToLower().Contains(keyword) ||
                        (u.Email ?? "").ToLower().Contains(keyword)
                    ).ToList();
                }

                // Filter by active
                if (active.HasValue)
                {
                    lecturers = lecturers.Where(u => u.Active == active.Value).ToList();
                }

                // Map to DTO and calculate courses created
                var allCourses = await _uow.Courses.GetAllAsync();
                var courseCounts = allCourses
                    .Where(c => !c.IsDeleted)
                    .GroupBy(c => c.CreatedBy)
                    .ToDictionary(g => g.Key, g => g.Count());
                
                var lecturerDtos = lecturers.Select(user => new LecturerForManagerDto
                {
                    UserId = user.UserId,
                    Name = user.FullName,
                    Email = user.Email,
                    AvatarUrl = user.AvatarUrl, 
                    Status = user.Active,
                    TotalCourseCreate = courseCounts.GetValueOrDefault(user.UserId, 0)
                }).ToList();

                var total = lecturerDtos.Count;
                var pagedItems = lecturerDtos
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                return Ok(new PagedResult<LecturerForManagerDto>
                {
                    Total = total,
                    Items = pagedItems,
                    Page = page,
                    PageSize = pageSize
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting lecturers for manager");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get user detail
        /// </summary>
        [HttpGet("{id}")]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<ActionResult<UserDto>> GetUser(int id)
        {
            try
            {
                var user = await _userService.GetUserByIdAsync(id);
                if (user == null)
                {
                    return NotFound();
                }
                return Ok(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user {UserId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Create new user
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<UserDto>> CreateUser(CreateUserDto createUserDto)
        {
            try
            {
                var user = await _userService.CreateUserAsync(createUserDto);
                return CreatedAtAction(nameof(GetUser), new { id = user.UserId }, user);
            }
            catch (Application.Exceptions.InvalidEmailDomainException ex)
            {
                return BadRequest(new
                {
                    error = "InvalidEmailDomain",
                    message = ex.Message,
                    fieldName = ex.FieldName,
                    fieldValue = ex.FieldValue,
                    requiredDomain = ex.RequiredDomain
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    error = "InvalidOperation",
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating user");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Activate/Deactivate user
        /// </summary>
        [HttpPatch("{id}/activate")]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin,Manager")]
        [ProducesResponseType(typeof(UserResponse), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> ActivateUser(int id, [FromBody] ActivateUserRequest request)
        {
            var user = await _uow.Users.GetByIdAsync(id);
            if (user == null || user.IsDeleted) return NotFound();

            if (user.Active == request.Active)
            {
                return BadRequest("No change in active state");
            }

            user.Active = request.Active;
            user.UpdatedAt = DateTime.UtcNow.AddHours(7);
            await _uow.Users.UpdateAsync(user);
            await _uow.SaveChangesAsync();

            var response = await MapUserToResponse(user);
            return Ok(response);
        }

        /// <summary>
        /// Delete user
        /// </summary>
        [HttpDelete("{id}")]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            try
            {
                var result = await _userService.DeleteUserAsync(id);
                if (!result)
                {
                    return NotFound();
                }
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user {UserId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Update user
        /// Manager can only update user info, not roles. Only Admin can update roles.
        /// </summary>
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<UserDto>> UpdateUser(int id, UpdateUserDto updateUserDto)
        {
            try
            {
                // Check if current user is Manager (not Admin)
                var isManager = User.IsInRole("Manager") && !User.IsInRole("Admin");
                
                // If Manager tries to update roles, remove RoleIds from DTO
                if (isManager && updateUserDto.RoleIds != null && updateUserDto.RoleIds.Any())
                {
                    // Manager cannot update roles, clear RoleIds
                    updateUserDto.RoleIds = new List<int>();
                }

                var user = await _userService.UpdateUserAsync(id, updateUserDto);
                if (user == null)
                {
                    return NotFound();
                }

                return Ok(user);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user {UserId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Update user level
        /// Managers can change employee level without altering other data.
        /// </summary>
        [HttpPatch("{id}/level")]
        [Authorize(Roles = "Admin,Manager,Lecturer")]
        [ProducesResponseType(typeof(UserDto), 200)]
        public async Task<ActionResult<UserDto>> UpdateUserLevel(int id, UpdateUserLevelRequest request)
        {
            if (request == null)
            {
                return BadRequest("Request body is required");
            }

            try
            {
                var isManagerOnly = User.IsInRole("Manager") && !User.IsInRole("Admin");
                if (isManagerOnly)
                {
                    var targetRoles = await _uow.UserRoles.FindAsync(ur => ur.UserId == id);
                    foreach (var targetRole in targetRoles)
                    {
                        var role = await _uow.Roles.GetByIdAsync(targetRole.RoleId);
                        if (role != null && (role.Name.Equals("Admin", StringComparison.OrdinalIgnoreCase) || role.Name.Equals("Manager", StringComparison.OrdinalIgnoreCase)))
                        {
                            return StatusCode(403, "Managers cannot change levels for Admin or other Manager accounts.");
                        }
                    }
                }

                var updatedUser = await _userService.UpdateUserLevelAsync(id, request.LevelId);
                if (updatedUser == null)
                {
                    return NotFound();
                }

                return Ok(updatedUser);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user level for user {UserId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get available user levels (distinct values).
        /// </summary>
        [HttpGet("levels")]
        [Authorize(Roles = "Admin,Manager,Employee,Lecturer")]
        [ProducesResponseType(typeof(IEnumerable<UserLevelLookupDto>), 200)]
        public async Task<ActionResult<IEnumerable<UserLevelLookupDto>>> GetAvailableLevels()
        {
            var levels = await _userService.GetAvailableLevelsAsync();
            return Ok(levels);
        }

        /// <summary>
        /// Download Excel template for bulk user import.
        /// </summary>
        [HttpGet("import-template")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<IActionResult> DownloadImportTemplate()
        {
            var fileBytes = await _userService.GenerateUserImportTemplateAsync();
            var fileName = $"user-import-template-{DateTime.UtcNow.AddHours(7):yyyyMMddHHmmss}.xlsx";
            return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        /// <summary>
        /// Update user roles
        /// Only Admin can update user roles for security reasons
        /// </summary>
        [HttpPatch("{id}/roles")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<UserDto>> UpdateUserRoles(int id, UpdateUserRoleDto dto)
        {
            try
            {
                // Get current user email to find user ID
                var currentUserEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue(JwtRegisteredClaimNames.Email);
                if (string.IsNullOrEmpty(currentUserEmail))
                {
                    return Unauthorized("Cannot identify current user");
                }

                var currentUser = await _uow.Users.FirstOrDefaultAsync(u => u.Email == currentUserEmail && !u.IsDeleted);
                if (currentUser == null)
                {
                    return Unauthorized("Current user not found");
                }

                // Prevent users from changing their own roles
                if (currentUser.UserId == id)
                {
                    return BadRequest("You cannot change your own roles");
                }

                var updatedUser = await _userService.UpdateUserRolesAsync(id, dto.RoleIds);
                if (updatedUser == null)
                    return NotFound();

                return Ok(updatedUser);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user roles for user {UserId}", id);
                return StatusCode(500, "Internal server error");
            }
        }


        /// <summary>
        /// Import users from Excel
        /// </summary>
        [HttpPost("import-excel")]
        [Authorize(Roles = "Admin,Manager")]
        [RequestSizeLimit(50_000_000)]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ImportUsersResultDto), 200)]
        public async Task<IActionResult> ImportExcel([FromForm] ImportUsersForm form)
        {
            if (form == null || form.File == null || form.File.Length == 0)
                return BadRequest("File is required");

            if (!form.File.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                return BadRequest("Only .xlsx files are supported");

            await using var stream = form.File.OpenReadStream();
            var result = await _userService.ImportUsersFromExcelAsync(stream, form.DryRun);
            return Ok(result);
        }

        // POST /api/users/{id}/upload-avatar
        //[HttpPost("{id}/upload-avatar")]
        //[Authorize]
        //[RequestSizeLimit(10_000_000)] // 10MB limit cho ảnh đại diện
        //[Consumes("multipart/form-data")]
        //public async Task<ActionResult<CloudinaryUploadResult>> UploadAvatar(int id, IFormFile file)
        //{
        //    try
        //    {
        //        // Kiểm tra quyền: user chỉ có thể upload ảnh của chính mình, trừ khi là Admin
        //        var currentUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        //        var isAdmin = User.IsInRole("Admin");
                
        //        if (!isAdmin && (string.IsNullOrEmpty(currentUserIdClaim) || int.Parse(currentUserIdClaim) != id))
        //        {
        //            return Forbid("Bạn chỉ có thể upload ảnh đại diện cho chính mình");
        //        }

        //        if (file == null || file.Length == 0)
        //        {
        //            return BadRequest("Không có file được upload");
        //        }

        //        // Validate file size (10MB max)
        //        if (file.Length > 10_000_000)
        //        {
        //            return BadRequest("File quá lớn. Kích thước tối đa là 10MB");
        //        }

        //        // Chỉ cho phép ảnh
        //        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        //        var extension = Path.GetExtension(file.FileName).ToLower();
        //        if (!allowedExtensions.Contains(extension))
        //        {
        //            return BadRequest($"Định dạng file không được hỗ trợ. Chỉ chấp nhận ảnh: {string.Join(", ", allowedExtensions)}");
        //        }

        //        // Kiểm tra user có tồn tại không
        //        var user = await _uow.Users.GetByIdAsync(id);
        //        if (user == null || user.IsDeleted)
        //        {
        //            return NotFound("User không tồn tại");
        //        }

        //        // Xóa ảnh cũ nếu có
        //        if (!string.IsNullOrEmpty(user.AvatarUrl))
        //        {
        //            // Lấy publicId từ URL (nếu có thể)
        //            try
        //            {
        //                var oldPublicId = ExtractPublicIdFromUrl(user.AvatarUrl);
        //                if (!string.IsNullOrEmpty(oldPublicId))
        //                {
        //                    await _cloudinaryService.DeleteFileAsync(oldPublicId);
        //                }
        //            }
        //            catch (Exception ex)
        //            {
        //                _logger.LogWarning(ex, "Không thể xóa ảnh cũ của user {UserId}", id);
        //            }
        //        }

        //        // Upload ảnh mới
        //        _logger.LogInformation("Starting avatar upload for user {UserId}, file: {FileName}, size: {FileSize} bytes", 
        //            id, file.FileName, file.Length);
                
        //        using var memoryStream = new MemoryStream();
        //        using (var stream = file.OpenReadStream())
        //        {
        //            await stream.CopyToAsync(memoryStream);
        //        }
        //        memoryStream.Position = 0;
                
        //        var uploadResult = await _cloudinaryService.UploadFileAsync(memoryStream, file.FileName, "users/avatars");
                
        //        if (string.IsNullOrEmpty(uploadResult.Url) || string.IsNullOrEmpty(uploadResult.PublicId))
        //        {
        //            _logger.LogError("Upload failed: URL or PublicId is empty. URL: {Url}, PublicId: {PublicId}", 
        //                uploadResult.Url, uploadResult.PublicId);
        //            return BadRequest("Upload ảnh lên Cloudinary thất bại. Vui lòng thử lại.");
        //        }

        //        // Cập nhật AvatarUrl cho user
        //        user.AvatarUrl = uploadResult.Url;
        //        user.UpdatedAt = DateTime.UtcNow;
        //        await _uow.Users.UpdateAsync(user);
        //        await _uow.SaveChangesAsync();

        //        _logger.LogInformation("Successfully uploaded avatar for user {UserId}", id);

        //        return Ok(new
        //        {
        //            url = uploadResult.Url,
        //            publicId = uploadResult.PublicId,
        //            format = uploadResult.Format,
        //            bytes = uploadResult.Bytes,
        //            fileName = file.FileName,
        //            userId = id
        //        });
        //    }
        //    catch (InvalidOperationException ex)
        //    {
        //        return BadRequest(ex.Message);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error uploading avatar for user {UserId}", id);
        //        return StatusCode(500, "Lỗi khi upload ảnh đại diện");
        //    }
        //}

        private string? ExtractPublicIdFromUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return null;

            try
            {
                // Cloudinary URL format có thể có nhiều dạng:
                // 1. https://res.cloudinary.com/{cloud_name}/{resource_type}/upload/{transformations}/{version}/{public_id}.{format}
                // 2. https://res.cloudinary.com/{cloud_name}/{resource_type}/upload/{public_id}.{format}
                // 3. https://res.cloudinary.com/{cloud_name}/{resource_type}/upload/v{version}/{public_id}.{format}
                // Ví dụ: https://res.cloudinary.com/demo/image/upload/v1234567890/users/avatars/abc123.jpg
                // Ví dụ: https://res.cloudinary.com/demo/image/upload/users/avatars/abc123.jpg
                
                if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
                    return null;

                var segments = uri.Segments;
                var uploadIndex = Array.IndexOf(segments, "upload/");
                
                if (uploadIndex < 0 || uploadIndex >= segments.Length - 1)
                    return null;

                // Lấy tất cả segments sau "upload/"
                var publicIdParts = segments.Skip(uploadIndex + 1).Select(s => s.TrimEnd('/'));
                var publicId = string.Join("", publicIdParts);
                
                // Loại bỏ version nếu có (format: v1234567890/)
                if (publicId.StartsWith("v") && publicId.Length > 1 && char.IsDigit(publicId[1]))
                {
                    var firstSlash = publicId.IndexOf('/');
                    if (firstSlash > 0)
                    {
                        publicId = publicId.Substring(firstSlash + 1);
                    }
                }
                
                // Bỏ extension (phần sau dấu chấm cuối cùng)
                var lastDot = publicId.LastIndexOf('.');
                if (lastDot > 0)
                {
                    publicId = publicId.Substring(0, lastDot);
                }
                
                return string.IsNullOrWhiteSpace(publicId) ? null : publicId;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error extracting publicId from URL: {Url}", url);
                return null;
            }
        }

        [HttpPut("me/update-with-avatar")]
        [Authorize(Roles = "Employee,Admin,Manager,Lecturer")]
        [RequestSizeLimit(10_000_000)]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<UserResponse>> UpdateUserWithAvatar(
            [FromForm] UpdateUserWithAvatarRequest request)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
                {
                    return Unauthorized("Không thể xác định người dùng.");
                }

                if (string.IsNullOrWhiteSpace(request.FullName))
                {
                    return BadRequest("FullName không được để trống.");
                }

                // Lấy user hiện tại
                var user = await _uow.Users.GetByIdAsync(userId);
                if (user == null || user.IsDeleted)
                    return NotFound("User not found");

                // Update thông tin cơ bản (user tự sửa, không chạm email/level/role)
                user.FullName = request.FullName;
                user.Phone = request.Phone;
                user.Location = request.Location;
                user.DateOfBirth = request.DateOfBirth;
                user.Gender = request.Gender;
                user.UpdatedAt = DateTime.UtcNow.AddHours(7);

                await _uow.Users.UpdateAsync(user);

                // Upload avatar nếu có
                if (request.Avatar != null)
                {
                    var file = request.Avatar;
                    var allowedExt = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                    var ext = Path.GetExtension(file.FileName).ToLower();

                    if (!allowedExt.Contains(ext))
                        return BadRequest($"Invalid file type. Allowed: {string.Join(", ", allowedExt)}");

                    // Xóa ảnh cũ trước khi upload ảnh mới
                    if (!string.IsNullOrEmpty(user.AvatarPublicId))
                    {
                        try
                        {
                            _logger.LogInformation("Attempting to delete old avatar for user {UserId} with publicId: {PublicId}", userId, user.AvatarPublicId);
                            var deleted = await _cloudinaryService.DeleteFileAsync(user.AvatarPublicId);
                            if (deleted)
                            {
                                _logger.LogInformation("Successfully deleted old avatar {PublicId} from Cloudinary for user {UserId}", user.AvatarPublicId, userId);
                            }
                            else
                            {
                                _logger.LogWarning("Failed to delete old avatar {PublicId} from Cloudinary for user {UserId}. Continuing with upload.", user.AvatarPublicId, userId);
                            }
                        }
                        catch (Exception ex)
                        {
                            // Log lỗi nhưng vẫn tiếp tục upload ảnh mới
                            _logger.LogError(ex, "Error deleting old avatar for user {UserId}. Continuing with upload.", userId);
                        }
                    }
                    // Fallback: Nếu không có AvatarPublicId nhưng có AvatarUrl, thử trích xuất từ URL
                    else if (!string.IsNullOrEmpty(user.AvatarUrl))
                    {
                        try
                        {
                            var publicId = ExtractPublicIdFromUrl(user.AvatarUrl);
                            if (!string.IsNullOrEmpty(publicId))
                            {
                                _logger.LogInformation("Attempting to delete old avatar for user {UserId} with extracted publicId: {PublicId}", userId, publicId);
                                var deleted = await _cloudinaryService.DeleteFileAsync(publicId);
                                if (deleted)
                                {
                                    _logger.LogInformation("Successfully deleted old avatar {PublicId} from Cloudinary for user {UserId}", publicId, userId);
                                }
                                else
                                {
                                    _logger.LogWarning("Failed to delete old avatar {PublicId} from Cloudinary for user {UserId}. Continuing with upload.", publicId, userId);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error deleting old avatar for user {UserId}. Continuing with upload.", userId);
                        }
                    }

                    using var ms = new MemoryStream();
                    await file.CopyToAsync(ms);
                    ms.Position = 0;

                    var upload = await _cloudinaryService.UploadFileAsync(ms, file.FileName, "users/avatars");

                    if (!string.IsNullOrEmpty(upload.Url))
                    {
                        user.AvatarUrl = upload.Url;
                        user.AvatarPublicId = upload.PublicId; // Lưu publicId để dễ dàng xóa sau này
                    }

                    user.UpdatedAt = DateTime.UtcNow.AddHours(7);   
                    await _uow.Users.UpdateAsync(user);
                }

                await _uow.SaveChangesAsync();

                var response = await MapUserToResponse(user);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in update-with-avatar");
                return StatusCode(500, "Internal server error");
            }
        }

        //[HttpPut("me")]
        //[Authorize(Roles = "Admin,Manager")]
        //public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateMyProfileDto dto)
        //{
        //    var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        //    if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
        //        return Unauthorized();

        //    // ⭐ Lấy lại thông tin hiện tại từ database
        //    var existingUser = await _userService.GetUserByIdAsync(userId);
        //    if (existingUser == null)
        //        return NotFound("Không tìm thấy user.");

        //    var existingRoles = await _uow.UserRoles.FindAsync(ur => ur.UserId == userId);
        //    var fallbackRoleIds = existingRoles.Select(r => r.RoleId).ToList();
        //    if (!fallbackRoleIds.Any())
        //    {
        //        return StatusCode(500, "User không có role hợp lệ để cập nhật.");
        //    }

        //    // ⭐ Tạo UpdateUserDto từ UpdateMyProfileDto
        //    var updateDto = new UpdateUserDto
        //    {
        //        FullName = dto.FullName,
        //        Email = string.IsNullOrWhiteSpace(dto.Email) ? existingUser.Email : dto.Email.Trim(),
        //        Phone = dto.Phone,
        //        Location = dto.Location,
        //        DateOfBirth = dto.DateOfBirth,
        //        Gender = dto.Gender,
        //        LevelId = dto.LevelId ?? existingUser.LevelId,
        //        Active = dto.Active ?? existingUser.Active,
        //        RoleIds = (dto.RoleIds != null && dto.RoleIds.Any()) ? dto.RoleIds : fallbackRoleIds
        //    };

        //    // Gọi vào service update
        //    var updatedUser = await _userService.UpdateUserAsync(userId, updateDto);

        //    if (updatedUser == null)
        //        return NotFound("Không tìm thấy user.");

        //    return Ok(updatedUser);
        //}


        /// <summary>
        /// Get user detail statistics for table display
        /// </summary>
        [HttpGet("{id}/detail-statistics")]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin,Manager")]
        [ProducesResponseType(typeof(UserDetailStatisticsDto), 200)]
        [ProducesResponseType(404)]
        // api được dùng để xem user-report
        public async Task<ActionResult<UserDetailStatisticsDto>> GetUserDetailStatistics(int id)
        {
            try
            {
                var statistics = await _userService.GetUserDetailStatisticsAsync(id);
                if (statistics == null)
                {
                    return NotFound();
                }
                return Ok(statistics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user detail statistics for user {UserId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get all employees detail statistics for table display
        /// </summary>
        [HttpGet("employees/detail-statistics")]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin,Manager")]
        [ProducesResponseType(typeof(PagedResult<UserDetailStatisticsDto>), 200)]
        // api được dùng để xem user-report
        public async Task<ActionResult<PagedResult<UserDetailStatisticsDto>>> GetAllEmployeeDetailStatistics(
            [FromQuery] string? searchTerm = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? dateFrom = null,
            [FromQuery] string? dateTo = null)
        {
            try
            {
                var statistics = await _userService.GetAllEmployeeDetailStatisticsAsync(searchTerm, page, pageSize, dateFrom, dateTo);
                return Ok(statistics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all employee detail statistics");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Export employees detail statistics to Excel
        /// </summary>
        [HttpGet("employees/detail-statistics/export-excel")]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin,Manager")]
        [ProducesResponseType(typeof(FileResult), 200)]
        public async Task<IActionResult> ExportEmployeeDetailStatisticsToExcel(
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? dateFrom = null,
            [FromQuery] string? dateTo = null)
        {
            try
            {
                var fileBytes = await _userService.ExportEmployeeDetailStatisticsToExcelAsync(searchTerm, dateFrom, dateTo);
                var fileName = $"employee-statistics-{DateTime.UtcNow.AddHours(7):yyyyMMddHHmmss}.xlsx";
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting employee detail statistics to Excel");
                return StatusCode(500, "Internal server error");
            }
        }

        private async Task<UserResponse> MapUserToResponse(User user)
        {
            var dto = _mapper.Map<UserResponse>(user);
            var urs = await _uow.UserRoles.FindAsync(ur => ur.UserId == user.UserId);
            var roleNames = new List<string>();
            foreach (var ur in urs)
            {
                var r = await _uow.Roles.GetByIdAsync(ur.RoleId);
                if (r != null) roleNames.Add(r.Name);
            }
            dto.Roles = roleNames.ToArray();
            dto.LevelId = user.LevelId;
            return dto;
        }
    }
}
