using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SkillUp.Application.DTOs;
using SkillUp.Application.Interfaces;
using SkillUp.Application.Exceptions;
using SkillUp.Domain.Entities;
using MiniExcelLibs;

namespace SkillUp.Application.Services
{
    public class UserService : IUserService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailService _emailService;
        private readonly ILogger<UserService> _logger;

        public UserService(IUnitOfWork unitOfWork, IEmailService emailService, ILogger<UserService> logger)
        {
            _unitOfWork = unitOfWork;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<IEnumerable<UserDto>> GetAllUsersAsync()
        {
            var users = await _unitOfWork.Users.GetAllAsync();
            var userDtos = new List<UserDto>();

            foreach (var user in users)
            {
                var userDto = await MapToUserDtoAsync(user);
                userDtos.Add(userDto);
            }

            return userDtos;
        }

        public async Task<IEnumerable<UserDto>> GetActiveUsersAsyncForManager()
        {
            var users = await _unitOfWork.Users.FindAsync(
                u => !u.UserRoles.Any(ur => ur.Role.Name == "Manager" || ur.Role.Name == "Admin"));


            var userDtos = new List<UserDto>();
            foreach (var user in users)
            {
                var userDto = await MapToUserDtoAsync(user);
                userDtos.Add(userDto);
            }
            return userDtos;
        }

        public async Task<UserDto?> GetUserByIdAsync(int id)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(id);
            if (user == null) return null;

            return await MapToUserDtoAsync(user);
        }

        public async Task<UserDto> CreateUserAsync(CreateUserDto createUserDto)
        {
            // Check roles for validation and password generation
            var allRoles = await _unitOfWork.Roles.GetAllAsync();
            var lecturerRole = allRoles.FirstOrDefault(r => r.Name == "Lecturer");
            var employeeRole = allRoles.FirstOrDefault(r => r.Name == "Employee");
            var managerRole = allRoles.FirstOrDefault(r => r.Name == "Manager");
            
            var isEmployeeOrLecturer = createUserDto.RoleIds.Any(roleId =>
            {
                var role = allRoles.FirstOrDefault(r => r.RoleId == roleId);
                return role != null && (role.Name == "Employee" || role.Name == "Lecturer");
            });

            var isManager = createUserDto.RoleIds.Any(roleId =>
            {
                var role = allRoles.FirstOrDefault(r => r.RoleId == roleId);
                return role != null && role.Name == "Manager";
            });

            // Validate email domain must be a real/valid domain (not fake domains like ahihi.com)
            // Allow: skillup.com, gmail.com, fpt.edu.vn, yahoo.com, outlook.com, etc.
            // Block: fake domains like ahihi.com, test123.com, etc.
            if (isEmployeeOrLecturer || isManager)
            {
                var emailDomain = createUserDto.Email.Split('@').LastOrDefault()?.ToLowerInvariant();
                if (string.IsNullOrEmpty(emailDomain))
                {
                    throw new InvalidEmailDomainException(
                        "Email domain is invalid",
                        "email",
                        createUserDto.Email,
                        "valid domain (e.g., skillup.com, gmail.com)"
                    );
                }

                // Check if domain is valid (has valid TLD)
                if (!IsValidEmailDomain(emailDomain))
                {
                    throw new InvalidEmailDomainException(
                        "Email domain is not valid. Please use a real email domain (e.g., @skillup.com, @gmail.com)",
                        "email",
                        createUserDto.Email,
                        "valid domain"
                    );
                }
            }

            // Check if email already exists
            var existingUser = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email == createUserDto.Email);
            if (existingUser != null)
            {
                throw new InvalidOperationException("Email already exists");
            }

            // Check if phone already exists (only if phone is provided)
            if (!string.IsNullOrWhiteSpace(createUserDto.Phone))
            {
                var normalizedPhone = createUserDto.Phone.Trim();
                var existingUserByPhone = await _unitOfWork.Users.FirstOrDefaultAsync(u => 
                    !u.IsDeleted && 
                    !string.IsNullOrWhiteSpace(u.Phone) && 
                    u.Phone.Trim() == normalizedPhone);
                if (existingUserByPhone != null)
                {
                    throw new InvalidOperationException("Số điện thoại đã được sử dụng");
                }
            }

            var (levelId, levelName) = await ResolveLevelAsync(createUserDto.LevelId);

            // Generate random password for Employee and Lecturer if password is empty/null
            string passwordToUse;
            string? generatedPassword = null;
            if (isEmployeeOrLecturer && string.IsNullOrWhiteSpace(createUserDto.Password))
            {
                // Generate random password (12 characters: uppercase, lowercase, numbers, special chars)
                generatedPassword = GenerateRandomPassword();
                passwordToUse = generatedPassword;
            }
            else if (string.IsNullOrWhiteSpace(createUserDto.Password))
            {
                // For Admin/Manager, password is required (or can be null for SSO)
                passwordToUse = createUserDto.Password ?? string.Empty;
            }
            else
            {
                passwordToUse = createUserDto.Password;
            }

            var user = new User
            {
                FullName = createUserDto.FullName,
                Email = createUserDto.Email,
                PasswordHash = string.IsNullOrWhiteSpace(passwordToUse) 
                    ? null 
                    : BCrypt.Net.BCrypt.HashPassword(passwordToUse),
                Phone = !string.IsNullOrWhiteSpace(createUserDto.Phone) ? createUserDto.Phone.Trim() : null,
                Location = createUserDto.Location,
                DateOfBirth = createUserDto.DateOfBirth,
                Gender = createUserDto.Gender,
                Level = levelName,
                LevelId = levelId,
                Active = true,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Users.AddAsync(user);
            await _unitOfWork.SaveChangesAsync();

            // Add user roles
            foreach (var roleId in createUserDto.RoleIds)
            {
                var userRole = new UserRole
                {
                    UserId = user.UserId,
                    RoleId = roleId
                };
                await _unitOfWork.UserRoles.AddAsync(userRole);
            }

            await _unitOfWork.SaveChangesAsync();

            // Send email with password for Employee and Lecturer
            if (isEmployeeOrLecturer && !string.IsNullOrEmpty(generatedPassword))
            {
                try
                {
                    await _emailService.SendAccountCreatedEmailAsync(
                        createUserDto.Email,
                        createUserDto.FullName,
                        generatedPassword
                    );
                    _logger.LogInformation("Account creation email sent successfully to {Email}", createUserDto.Email);
                }
                catch (Exception ex)
                {
                    // Log error but don't fail user creation if email fails
                    _logger.LogError(ex, "Failed to send account creation email to {Email}. User was created successfully but email notification failed.", createUserDto.Email);
                    // Continue - user is already created, email failure is not critical
                }
            }

            return await MapToUserDtoAsync(user);
        }

        public async Task<UserDto?> UpdateUserAsync(int id, UpdateUserDto updateUserDto)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(id);
            if (user == null) return null;

            // Normalize phone (trim whitespace)
            var normalizedPhone = !string.IsNullOrWhiteSpace(updateUserDto.Phone) 
                ? updateUserDto.Phone.Trim() 
                : null;
            var currentPhone = !string.IsNullOrWhiteSpace(user.Phone) 
                ? user.Phone.Trim() 
                : null;

            // Check if phone already exists (only if phone is provided and different from current)
            if (!string.IsNullOrWhiteSpace(normalizedPhone) && normalizedPhone != currentPhone)
            {
                var existingUserByPhone = await _unitOfWork.Users.FirstOrDefaultAsync(u => 
                    !u.IsDeleted && 
                    !string.IsNullOrWhiteSpace(u.Phone) && 
                    u.Phone.Trim() == normalizedPhone && 
                    u.UserId != id);
                if (existingUserByPhone != null)
                {
                    throw new InvalidOperationException("Số điện thoại đã được sử dụng");
                }
            }

            user.FullName = updateUserDto.FullName;
            user.Email = updateUserDto.Email;
            user.Phone = normalizedPhone;
            user.Location = updateUserDto.Location;
            user.DateOfBirth = updateUserDto.DateOfBirth;
            user.Gender = updateUserDto.Gender;
            if (updateUserDto.LevelId.HasValue)
            {
                if (updateUserDto.LevelId.Value <= 0)
                {
                    user.LevelId = null;
                    user.Level = null;
                }
                else
                {
                    var (levelId, levelName) = await ResolveLevelAsync(updateUserDto.LevelId);
                    user.LevelId = levelId;
                    user.Level = levelName;
                }
            }
            user.Active = updateUserDto.Active;
            user.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.Users.UpdateAsync(user);

            // Update user roles
            var existingRoles = await _unitOfWork.UserRoles.FindAsync(ur => ur.UserId == id);
            await _unitOfWork.UserRoles.DeleteRangeAsync(existingRoles);

            foreach (var roleId in updateUserDto.RoleIds)
            {
                var userRole = new UserRole
                {
                    UserId = id,
                    RoleId = roleId
                };
                await _unitOfWork.UserRoles.AddAsync(userRole);
            }

            await _unitOfWork.SaveChangesAsync();

            return await MapToUserDtoAsync(user);
        }

        public async Task<bool> DeleteUserAsync(int id)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(id);
            if (user == null) return false;

            user.IsDeleted = true;
            user.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Users.UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<bool> UserExistsAsync(int id)
        {
            return await _unitOfWork.Users.ExistsAsync(u => u.UserId == id && !u.IsDeleted);
        }

        public async Task<UserDto?> GetUserByEmailAsync(string email)
        {
            var user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted);
            if (user == null) return null;

            return await MapToUserDtoAsync(user);
        }

        public async Task<UserDto?> UpdateUserRolesAsync(int userId, List<int> roleIds)
        {
            var user = await _unitOfWork.Users
                .Include(u => u.UserRoles)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
                return null;

            // Xoa role cu
            user.UserRoles.Clear();

            // Gan role moi
            foreach (var roleId in roleIds)
            {
                user.UserRoles.Add(new UserRole
                {
                    UserId = userId,
                    RoleId = roleId
                });
            }

            await _unitOfWork.SaveChangesAsync();

            return await MapToUserDtoAsync(user);
        }

        public async Task<UserDto?> UpdateUserLevelAsync(int userId, int? levelId)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user == null || user.IsDeleted)
            {
                return null;
            }

            if (levelId.HasValue)
            {
                if (levelId.Value <= 0)
                {
                    user.LevelId = null;
                    user.Level = null;
                }
                else
                {
                    var (resolvedId, resolvedName) = await ResolveLevelAsync(levelId);
                    user.LevelId = resolvedId;
                    user.Level = resolvedName;
                }
            }

            user.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.Users.UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync();

            return await MapToUserDtoAsync(user);
        }

        public async Task<IEnumerable<UserLevelLookupDto>> GetAvailableLevelsAsync()
        {
            var items = await _unitOfWork.UserLevelLookups
                .GetQueryable()
                .Where(l => !l.IsDeleted && l.IsActive)
                .OrderBy(l => l.DisplayOrder)
                .ThenBy(l => l.Name)
                .ToListAsync();

            return items.Select(l => new UserLevelLookupDto
            {
                LevelId = l.LevelId,
                Name = l.Name,
                Description = l.Description,
                DisplayOrder = l.DisplayOrder,
                IsActive = l.IsActive
            });
        }

        public Task<byte[]> GenerateUserImportTemplateAsync()
        {
            var templateRows = new[]
            {
                new
                {
                    FullName = "Nguyen Van A",
                    Email = "employee@skillup.com",
                    Level = "Junior" // Có thể là tên Level hoặc LevelId (số)
                }
            };

            using var stream = new MemoryStream();
            MiniExcel.SaveAs(stream, templateRows);
            return Task.FromResult(stream.ToArray());
        }

        private async Task<(int? levelId, string? levelName)> ResolveLevelAsync(int? levelId)
        {
            if (!levelId.HasValue || levelId.Value <= 0)
            {
                return (null, null);
            }

            var level = await _unitOfWork.UserLevelLookups.GetByIdAsync(levelId.Value);
            if (level == null || level.IsDeleted)
            {
                throw new InvalidOperationException("LevelId không hợp lệ");
            }

            if (!level.IsActive)
            {
                throw new InvalidOperationException("Level đang bị vô hiệu hóa");
            }

            return (level.LevelId, level.Name);
        }


        private async Task<UserDto> MapToUserDtoAsync(User user)
        {
            var userRoles = await _unitOfWork.UserRoles.FindAsync(ur => ur.UserId == user.UserId);
            var roles = new List<string>();

            foreach (var userRole in userRoles)
            {
                var role = await _unitOfWork.Roles.GetByIdAsync(userRole.RoleId);
                if (role != null)
                {
                    roles.Add(role.Name);
                }
            }

            return new UserDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                AvatarUrl = user.AvatarUrl,
                Phone = user.Phone,
                Location = user.Location,
                DateOfBirth = user.DateOfBirth,
                Gender = user.Gender,
                Level = user.Level,
                LevelId = user.LevelId,
                Active = user.Active,
                CreatedAt = user.CreatedAt,
                Roles = roles
            };
        }



        public async Task<ImportUsersResultDto> ImportUsersFromExcelAsync(Stream fileStream, bool dryRun)
        {
            if (fileStream == null || !fileStream.CanRead)
                throw new ArgumentException("Invalid file stream");

            var result = new ImportUsersResultDto();

            // Preload roles, levels and users for validation
            var allRoles = (await _unitOfWork.Roles.GetAllAsync()).ToList();
            var roleNameToId = allRoles.ToDictionary(r => r.Name.Trim().ToLowerInvariant(), r => r.RoleId);
            var allLevels = (await _unitOfWork.UserLevelLookups.GetAllAsync())
                .Where(l => !l.IsDeleted && l.IsActive)
                .ToList();
            var levelNameToId = allLevels.ToDictionary(l => l.Name.Trim().ToLowerInvariant(), l => l.LevelId);
            var users = (await _unitOfWork.Users.GetAllAsync()).Where(u => !u.IsDeleted).ToList();
            var emailToUser = users.ToDictionary(u => (u.Email ?? string.Empty).Trim().ToLowerInvariant(), u => u);

            var rows = MiniExcel.Query(fileStream).Cast<IDictionary<string, object>>().ToList();
            var rowNumber = 0; // Bắt đầu từ 0, sẽ tăng sau khi xác định không phải header
            var headerTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "fullname","email","level"
            };

            // PASS 1: Validate tất cả rows trước (không import gì)
            var validatedRows = new List<(int rowNumber, string fullName, string email, int? levelId, string? levelName)>();
            
            foreach (var row in rows)
            {

                string GetByAliases(params string[] aliases)
                {
                    foreach (var alias in aliases)
                    {
                        // Tìm key match (case-insensitive, trim spaces)
                        var match = row.Keys.FirstOrDefault(k => 
                            string.Equals((k?.ToString() ?? string.Empty).Trim(), alias.Trim(), StringComparison.OrdinalIgnoreCase));
                        
                        if (match != null && row.TryGetValue(match, out var val))
                        {
                            if (val != null)
                            {
                                var strVal = val.ToString()?.Trim() ?? string.Empty;
                                if (!string.IsNullOrWhiteSpace(strVal))
                                {
                                    return strVal;
                                }
                            }
                        }
                    }
                    return string.Empty;
                }

                // Debug: Log actual keys for troubleshooting
                if (rowNumber == 2) // First data row
                {
                    var actualKeys = string.Join(", ", row.Keys.Select(k => $"'{k}'"));
                    _logger.LogInformation("Excel row keys: {Keys}", actualKeys);
                }

                var email = GetByAliases("Email", "E-mail", "Email Address", "Mail", "email", "EMAIL");
                var fullName = GetByAliases("FullName", "Name", "Full Name", "fullname", "FULLNAME", "Fullname");
                var levelStr = GetByAliases("Level", "Chức vụ", "Position", "level", "LEVEL", "LevelId", "levelid");

                // Fallback: Nếu không tìm thấy theo tên cột, thử đọc theo vị trí cột (thứ tự: FullName, Email, Level)
                // Lấy tất cả values từ row (theo thứ tự cột)
                var rowValuesArray = row.Values
                    .Select(v => v?.ToString()?.Trim())
                    .ToArray();
                
                // Nếu không tìm thấy theo tên, thử đọc theo vị trí (bỏ qua header row)
                if (rowValuesArray.Length >= 3)
                {
                    var firstVal = rowValuesArray[0] ?? string.Empty;
                    // Nếu giá trị đầu tiên không phải là header token → đây là data row
                    if (!headerTokens.Contains(firstVal, StringComparer.OrdinalIgnoreCase))
                    {
                        if (string.IsNullOrWhiteSpace(fullName) && rowValuesArray.Length > 0 && !string.IsNullOrWhiteSpace(rowValuesArray[0]))
                            fullName = rowValuesArray[0];
                        if (string.IsNullOrWhiteSpace(email) && rowValuesArray.Length > 1 && !string.IsNullOrWhiteSpace(rowValuesArray[1]))
                            email = rowValuesArray[1];
                        if (string.IsNullOrWhiteSpace(levelStr) && rowValuesArray.Length > 2 && !string.IsNullOrWhiteSpace(rowValuesArray[2]))
                            levelStr = rowValuesArray[2];
                    }
                }

                if (string.IsNullOrWhiteSpace(email))
                {
                    // Fallback: take first column value
                    var firstVal = row.Values.FirstOrDefault(v => v != null)?.ToString()?.Trim() ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(firstVal))
                    {
                        email = firstVal;
                    }
                }

                if (email.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
                {
                    var idx = email.IndexOf(':');
                    if (idx >= 0 && idx + 1 < email.Length)
                    {
                        email = email[(idx + 1)..];
                    }
                }

                var rowValues = row.Values
                    .Select(v => v?.ToString()?.Trim())
                    .Where(v => !string.IsNullOrEmpty(v))
                    .Select(v => v!)
                    .ToList();

                var looksLikeHeaderRow = rowValues.Count > 0 && rowValues.All(v => headerTokens.Contains(v));
                if (looksLikeHeaderRow)
                {
                    continue; // Skip header row, không tăng rowNumber
                }

                // Tăng rowNumber sau khi xác định đây là data row (không phải header)
                rowNumber++;
                result.TotalRows++;

                // Excel row number = rowNumber + 1 (vì Excel row 1 là header)
                var excelRowNumber = rowNumber + 1;

                // Basic validations - chỉ 3 trường: FullName, Email, Level
                // Validate FullName
                if (string.IsNullOrWhiteSpace(fullName))
                {
                    result.Errors.Add(new ImportUsersRowError { RowNumber = excelRowNumber, Message = "Họ tên không được để trống" });
                    continue;
                }
                fullName = fullName.Trim();
                if (fullName.Length < 2)
                {
                    result.Errors.Add(new ImportUsersRowError { RowNumber = excelRowNumber, Message = "Họ tên phải có ít nhất 2 ký tự" });
                    continue;
                }
                if (fullName.Length > 200)
                {
                    result.Errors.Add(new ImportUsersRowError { RowNumber = excelRowNumber, Message = "Họ tên không được vượt quá 200 ký tự" });
                    continue;
                }

                // Validate Email
                if (string.IsNullOrWhiteSpace(email))
                {
                    result.Errors.Add(new ImportUsersRowError { RowNumber = excelRowNumber, Message = "Email không được để trống" });
                    continue;
                }
                email = email.Trim();
                
                // Kiểm tra email có khoảng trắng
                if (email.Contains(' '))
                {
                    result.Errors.Add(new ImportUsersRowError { RowNumber = excelRowNumber, Message = "Email không được chứa khoảng trắng" });
                    continue;
                }
                
                if (email.Length > 255)
                {
                    result.Errors.Add(new ImportUsersRowError { RowNumber = excelRowNumber, Message = "Email không được vượt quá 255 ký tự" });
                    continue;
                }
                
                // Kiểm tra email có đúng 1 ký tự @
                var atCount = email.Count(c => c == '@');
                if (atCount == 0)
                {
                    result.Errors.Add(new ImportUsersRowError { RowNumber = excelRowNumber, Message = "Email phải chứa ký tự @" });
                    continue;
                }
                if (atCount > 1)
                {
                    result.Errors.Add(new ImportUsersRowError { RowNumber = excelRowNumber, Message = "Email chỉ được chứa 1 ký tự @" });
                    continue;
                }
                
                // Validate email format using regex
                var emailRegex = new System.Text.RegularExpressions.Regex(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$");
                if (!emailRegex.IsMatch(email))
                {
                    result.Errors.Add(new ImportUsersRowError { RowNumber = excelRowNumber, Message = "Email không hợp lệ. Định dạng email không đúng" });
                    continue;
                }

                // Validate email domain (giống CreateUserAsync) - cho Employee
                var emailDomain = email.Split('@').LastOrDefault()?.ToLowerInvariant();
                if (string.IsNullOrEmpty(emailDomain))
                {
                    result.Errors.Add(new ImportUsersRowError { RowNumber = excelRowNumber, Message = "Email domain is invalid" });
                    continue;
                }

                if (!IsValidEmailDomain(emailDomain))
                {
                    result.Errors.Add(new ImportUsersRowError { RowNumber = excelRowNumber, Message = "Email domain không được phép. Chỉ chấp nhận email @gmail.com hoặc @skillup.com" });
                    continue;
                }

                // Validate Level - bắt buộc phải có
                if (string.IsNullOrWhiteSpace(levelStr))
                {
                    result.Errors.Add(new ImportUsersRowError { RowNumber = excelRowNumber, Message = "Level không được để trống" });
                    continue;
                }

                // Resolve Level - có thể là tên hoặc ID
                int? levelId = null;
                string? levelName = null;
                levelStr = levelStr.Trim();
                
                // Thử parse thành int (LevelId)
                if (int.TryParse(levelStr, out var parsedLevelId))
                {
                    var level = allLevels.FirstOrDefault(l => l.LevelId == parsedLevelId);
                    if (level != null)
                    {
                        levelId = level.LevelId;
                        levelName = level.Name;
                    }
                    else
                    {
                        result.Errors.Add(new ImportUsersRowError { RowNumber = excelRowNumber, Message = $"LevelId không hợp lệ: {levelStr}" });
                        continue;
                    }
                }
                else
                {
                    // Thử tìm theo tên
                    var levelKey = levelStr.ToLowerInvariant();
                    if (levelNameToId.TryGetValue(levelKey, out var foundLevelId))
                    {
                        var level = allLevels.FirstOrDefault(l => l.LevelId == foundLevelId);
                        if (level != null)
                        {
                            levelId = level.LevelId;
                            levelName = level.Name;
                        }
                    }
                    else
                    {
                        result.Errors.Add(new ImportUsersRowError { RowNumber = excelRowNumber, Message = $"Level không tìm thấy: {levelStr}" });
                        continue;
                    }
                }

                // Mặc định role là Employee
                var roleIds = new List<int>();
                if (roleNameToId.TryGetValue("employee", out var empId))
                {
                    roleIds.Add(empId);
                }
                else
                {
                    result.Errors.Add(new ImportUsersRowError { RowNumber = excelRowNumber, Message = "Role 'Employee' không tồn tại trong hệ thống" });
                    continue;
                }

                var emailKey = email.Trim().ToLowerInvariant();
                var exists = emailToUser.TryGetValue(emailKey, out var existing);

                if (exists)
                {
                    result.Errors.Add(new ImportUsersRowError { RowNumber = excelRowNumber, Message = "Email already exists" });
                    continue;
                }

                // Lưu thông tin row đã validate để import sau (lưu excelRowNumber để nhất quán)
                validatedRows.Add((excelRowNumber, fullName, email, levelId, levelName));
            }

            // Nếu có bất kỳ lỗi nào → chặn toàn bộ import, return ngay
            if (result.Errors.Count > 0)
            {
                result.ErrorCount = result.Errors.Count;
                return result;
            }

            // PASS 2: Tất cả rows đều hợp lệ → Bắt đầu import
            if (dryRun)
            {
                result.SuccessCount = validatedRows.Count;
                result.ErrorCount = 0;
                return result;
            }

            foreach (var (validatedRowNumber, validatedFullName, validatedEmail, validatedLevelId, validatedLevelName) in validatedRows)
            {
                // Get Employee role ID
                if (!roleNameToId.TryGetValue("employee", out var employeeRoleId))
                {
                    // Should not happen as we validated earlier, but just in case
                    result.Errors.Add(new ImportUsersRowError { RowNumber = validatedRowNumber, Message = "Role 'Employee' không tồn tại trong hệ thống" });
                    continue;
                }

                // Generate random password (giống CreateUserAsync)
                var generatedPassword = GenerateRandomPassword();

                var user = new User
                {
                    FullName = validatedFullName,
                    Email = validatedEmail,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(generatedPassword),
                    Level = validatedLevelName,
                    LevelId = validatedLevelId,
                    Active = true,
                    CreatedAt = DateTime.UtcNow
                };
                await _unitOfWork.Users.AddAsync(user);
                await _unitOfWork.SaveChangesAsync();

                // Add user roles (mặc định Employee)
                await _unitOfWork.UserRoles.AddAsync(new UserRole { UserId = user.UserId, RoleId = employeeRoleId });
                await _unitOfWork.SaveChangesAsync();

                // Send email with password (giống CreateUserAsync)
                try
                {
                    await _emailService.SendAccountCreatedEmailAsync(
                        validatedEmail,
                        validatedFullName,
                        generatedPassword
                    );
                    _logger.LogInformation("Account creation email sent successfully to {Email}", validatedEmail);
                }
                catch (Exception ex)
                {
                    // Log error but don't fail user creation if email fails
                    _logger.LogError(ex, "Failed to send account creation email to {Email}. User was created successfully but email notification failed.", validatedEmail);
                }

                result.SuccessCount++;
            }

            result.ErrorCount = result.Errors.Count;
            return result;
        }

        // service được dùng để lấy thống kê chi tiết của user, cũng truyền id của user cần lấy thống kê
        public async Task<UserDetailStatisticsDto?> GetUserDetailStatisticsAsync(int userId)
        {
            // Lấy thông tin user
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user == null || user.IsDeleted)
            {
                return null;
            }

            // Lấy tất cả enrollments của user
            var enrollments = await _unitOfWork.Enrollments
                .FindAsync(e => e.UserId == userId && !e.IsDeleted);

            // Tính course statistics
            var totalCourses = enrollments.Count(); // Tổng số course đã enroll
            var completedCourses = enrollments.Count(e => e.Status == "Completed"); // Số course đã hoàn thành
            var inProgressCourses = enrollments.Count(e => e.Status == "InProgress"); // Số course đang học
            var failedCourses = enrollments.Count(e => e.Status == "Failed"); // Số course đã thất bại

            // Tính Completion Rate: tổng completed / tổng tất cả course đã hoàn thành (completed + failed)
            var totalCompletedOrFailed = completedCourses + failedCourses;
            var completionRate = totalCompletedOrFailed > 0
                ? Math.Round((decimal)completedCourses / totalCompletedOrFailed * 100, 2)
                : 0;

            // Tính Learning Time: tổng duration của tất cả sublessons của các course đã enroll
            var enrolledCourseIds = enrollments.Select(e => e.CourseId).ToList();
            var learningTimeInSeconds = 0;

            if (enrolledCourseIds.Any())
            {
                // Lấy tất cả lessons của các course đã enroll
                var lessons = await _unitOfWork.Lessons
                    .FindAsync(l => enrolledCourseIds.Contains(l.CourseId) && !l.IsDeleted);

                var lessonIds = lessons.Select(l => l.LessonId).ToList();

                if (lessonIds.Any())
                {
                    // Lấy tất cả sublessons của các lessons này
                    var subLessons = await _unitOfWork.SubLessons
                        .FindAsync(sl => lessonIds.Contains(sl.LessonId) && !sl.IsDeleted);

                    // Tính tổng duration (đơn vị: seconds)
                    learningTimeInSeconds = subLessons.Sum(sl => sl.Duration);
                }
            }

            // Chuyển đổi từ seconds sang giờ (chia cho 3600)
            var learningTimeInHours = Math.Round((decimal)learningTimeInSeconds, 2);

            // Tính Quiz Score: trung bình quiz score của các course completed/failed
            decimal? quizScore = null;
            var completedOrFailedCourseIds = enrollments
                .Where(e => e.Status == "Completed" || e.Status == "Failed")
                .Select(e => e.CourseId)
                .ToList();

            if (completedOrFailedCourseIds.Any())
            {
                // Lấy tất cả quizzes của các course completed/failed
                var quizzes = await _unitOfWork.Quizzes
                    .FindAsync(q => completedOrFailedCourseIds.Contains(q.CourseId) && !q.IsDeleted);

                var quizIds = quizzes.Select(q => q.QuizId).ToList();

                if (quizIds.Any())
                {
                    // Lấy tất cả quiz attempts đã submit của user cho các quiz này
                    var quizAttempts = await _unitOfWork.QuizAttempts
                        .FindAsync(qa => qa.UserId == userId && quizIds.Contains(qa.QuizId) && qa.SubmittedAt.HasValue && qa.Score.HasValue);

                    if (quizAttempts.Any())
                    {
                        // Tính trung bình score của tất cả attempts
                        quizScore = Math.Round(quizAttempts.Average(qa => qa.Score!.Value), 2);
                    }
                }
            }

            // Lấy Last Activity: từ LearningProgresses với Status != 'NotStarted', ORDER BY LastAccessedAt DESC
            var lastProgress = await _unitOfWork.LearningProgresses
                .GetQueryable()
                .Where(lp => lp.UserId == userId && lp.Status != "NotStarted" && !lp.IsDeleted)
                .OrderByDescending(lp => lp.LastAccessedAt)
                .FirstOrDefaultAsync();

            var lastActivity = lastProgress?.LastAccessedAt;

            // Tính Avg Progress: trung bình ProgressPct của tất cả LearningProgresses (Status != 'NotStarted')
            decimal? avgProgress = null;
            var allProgresses = await _unitOfWork.LearningProgresses
                .GetQueryable()
                .Where(lp => lp.UserId == userId && lp.Status != "NotStarted" && !lp.IsDeleted)
                .ToListAsync();

            if (allProgresses.Any())
            {
                avgProgress = Math.Round(allProgresses.Average(lp => lp.ProgressPct), 2);
            }

            // Lấy roles để xác định status
            var userRoles = await _unitOfWork.UserRoles.FindAsync(ur => ur.UserId == userId);
            var roles = new List<string>();
            foreach (var userRole in userRoles)
            {
                var role = await _unitOfWork.Roles.GetByIdAsync(userRole.RoleId);
                if (role != null)
                {
                    roles.Add(role.Name);
                }
            }

            return new UserDetailStatisticsDto
            {
                UserId = user.UserId,
                AvatarUrl = user.AvatarUrl,
                FullName = user.FullName,
                Email = user.Email,
                Level = user.Level,
                Course = new UserCourseStatistics
                {
                    Total = totalCourses,
                    Completed = completedCourses,
                    InProgress = inProgressCourses,
                    Failed = failedCourses
                },
                CompletionRate = completionRate,
                LearningTime = learningTimeInHours,
                QuizScore = quizScore,
                AvgProgress = avgProgress,
                LastActivity = lastActivity,
                Status = user.Active ? "Active" : "Inactive"
            };
        }

        public async Task<PagedResult<UserDetailStatisticsDto>> GetAllEmployeeDetailStatisticsAsync(string? searchTerm = null, int page = 1, int pageSize = 20, string? dateFrom = null, string? dateTo = null)
        {
            // Validate pagination parameters
            if (page <= 0) page = 1;
            if (pageSize <= 0) pageSize = 20;

            // Lấy tất cả roles
            var allRoles = await _unitOfWork.Roles.GetAllAsync();
            var employeeRole = allRoles.FirstOrDefault(r => r.Name == "Employee");
            var managerRole = allRoles.FirstOrDefault(r => r.Name == "Manager");
            var adminRole = allRoles.FirstOrDefault(r => r.Name == "Admin");

            // Nếu không có role Employee thì trả về rỗng
            if (employeeRole == null)
            {
                // Không có Employee role → không có employee nào cả
                return new PagedResult<UserDetailStatisticsDto>
                {
                    Total = 0,
                    Items = new List<UserDetailStatisticsDto>(),
                    Page = page,
                    PageSize = pageSize
                };
            }

            // Tạo tập hợp roleIds của Manager/Admin để lọc
            var managerRoleIds = new HashSet<int>();
            // Nếu có role Manager/Admin thì thêm vào tập hợp
            if (managerRole != null) managerRoleIds.Add(managerRole.RoleId);
            if (adminRole != null) managerRoleIds.Add(adminRole.RoleId);

            // Lấy tất cả users và user roles
            var allUsers = await _unitOfWork.Users.GetAllAsync();
            var allUserRoles = await _unitOfWork.UserRoles.GetAllAsync();

            // Filter employees (có role Employee nhưng không có role Manager/Admin)
            var employees = allUsers
                .Where(u => !u.IsDeleted)
                .Where(u =>
                {
                    // Lấy tất cả roleIds của user
                    var userRoleIds = allUserRoles
                        .Where(ur => ur.UserId == u.UserId)
                        .Select(ur => ur.RoleId)
                        .ToHashSet();
                    // Kiểm tra có role Employee và không có role Manager/Admin
                    return userRoleIds.Contains(employeeRole.RoleId) &&
                           !userRoleIds.Any(rid => managerRoleIds.Contains(rid));
                })
                .ToList();

            // Filter by search term (name, email)
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                // Chuẩn hóa search term
                var term = searchTerm.Trim().ToLowerInvariant();
                // Lọc employees theo tên hoặc email chứa term và chuyển về danh sách
                employees = employees.Where(u =>
                    (u.FullName ?? "").ToLower().Contains(term) ||
                    (u.Email ?? "").ToLower().Contains(term)
                ).ToList();
            }

            // Apply date filter (filter theo CreatedAt hoặc LastActivity)
            // Parse dateFrom và dateTo (format: yyyy-MM-dd, coi như GMT+7, convert sang UTC)
            DateTime? fromDateUtc = null;
            DateTime? toDateUtc = null;
            
            if (!string.IsNullOrWhiteSpace(dateFrom) && DateTime.TryParseExact(dateFrom, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var parsedFromDate))
            {
                // Coi dateFrom là 00:00:00 GMT+7, convert sang UTC (trừ 7 giờ)
                var fromDateVietnam = parsedFromDate.Date; // 2025-12-22 00:00:00 (GMT+7)
                fromDateUtc = fromDateVietnam.AddHours(-7); // 2025-12-21 17:00:00 UTC
            }
            
            if (!string.IsNullOrWhiteSpace(dateTo) && DateTime.TryParseExact(dateTo, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var parsedToDate))
            {
                // Coi dateTo là 23:59:59.999 GMT+7, convert sang UTC (trừ 7 giờ)
                var toDateVietnam = parsedToDate.Date.AddDays(1).AddTicks(-1); // 2025-12-22 23:59:59.999 (GMT+7)
                toDateUtc = toDateVietnam.AddHours(-7); // 2025-12-22 16:59:59.999 UTC
            }

            // Tính total trước khi phân trang (nhưng sau khi filter date)
            // Tạm thời filter theo CreatedAt trong query, sau đó sẽ filter theo LastActivity sau khi tính toán
            if (fromDateUtc.HasValue || toDateUtc.HasValue)
            {
                // Filter theo CreatedAt trước (hiệu quả hơn) - CreatedAt đã là UTC trong DB
                if (fromDateUtc.HasValue)
                {
                    employees = employees.Where(u => u.CreatedAt >= fromDateUtc.Value).ToList();
                }
                if (toDateUtc.HasValue)
                {
                    employees = employees.Where(u => u.CreatedAt <= toDateUtc.Value).ToList();
                }
            }

            // Tính total trước khi phân trang
            var total = employees.Count;

            // Phân trang trước khi tính statistics (để tối ưu performance)
            var pagedEmployees = employees
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            // Tính statistics cho từng employee trong trang hiện tại
            var result = new List<UserDetailStatisticsDto>();
            foreach (var employee in pagedEmployees)
            {
                var statistics = await GetUserDetailStatisticsAsync(employee.UserId);
                if (statistics != null)
                {
                    // Filter theo LastActivity nếu có date filter (ưu tiên LastActivity hơn CreatedAt)
                    // LastActivity đã là UTC trong DB (từ LearningProgress.LastAccessedAt)
                    if (fromDateUtc.HasValue || toDateUtc.HasValue)
                    {
                        // Nếu có LastActivity, dùng LastActivity để filter
                        // Nếu không có LastActivity, dùng CreatedAt (đã filter ở trên)
                        var activityDate = statistics.LastActivity ?? employee.CreatedAt;
                        
                        if (fromDateUtc.HasValue && activityDate < fromDateUtc.Value)
                        {
                            continue; // Skip nếu LastActivity < fromDateUtc
                        }
                        if (toDateUtc.HasValue && activityDate > toDateUtc.Value)
                        {
                            continue; // Skip nếu LastActivity > toDateUtc
                        }
                    }
                    
                    result.Add(statistics);
                }
            }

            // Nếu có date filter và filter theo LastActivity, cần tính lại total
            // (vì có thể một số employees bị loại bỏ sau khi tính LastActivity)
            // Chỉ tính lại total nếu đang ở page đầu tiên và có date filter
            if ((fromDateUtc.HasValue || toDateUtc.HasValue) && page == 1 && pageSize < int.MaxValue)
            {
                // Tính lại total bằng cách filter tất cả employees theo LastActivity
                var allResult = new List<UserDetailStatisticsDto>();
                foreach (var employee in employees)
                {
                    var statistics = await GetUserDetailStatisticsAsync(employee.UserId);
                    if (statistics != null)
                    {
                        var activityDate = statistics.LastActivity ?? employee.CreatedAt;
                        
                        if (fromDateUtc.HasValue && activityDate < fromDateUtc.Value)
                        {
                            continue;
                        }
                        if (toDateUtc.HasValue && activityDate > toDateUtc.Value)
                        {
                            continue;
                        }
                        
                        allResult.Add(statistics);
                    }
                }
                total = allResult.Count;
            }
            else if ((fromDateUtc.HasValue || toDateUtc.HasValue) && pageSize >= int.MaxValue)
            {
                // Khi export (pageSize = int.MaxValue), total = số items thực tế sau khi filter
                total = result.Count;
            }

            return new PagedResult<UserDetailStatisticsDto>
            {
                Total = total,
                Items = result,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<byte[]> ExportEmployeeDetailStatisticsToExcelAsync(string? searchTerm = null, string? dateFrom = null, string? dateTo = null)
        {
            // Lấy danh sách employees với statistics (lấy tất cả, không phân trang)
            var pagedResult = await GetAllEmployeeDetailStatisticsAsync(searchTerm, page: 1, pageSize: int.MaxValue, dateFrom, dateTo);
            var employees = pagedResult.Items;

            // Tạo danh sách objects để export với đánh số thứ tự
            var exportData = employees.Select((e, index) => new
            {
                STT = index + 1,
                HoTen = e.FullName,
                Email = e.Email,
                CapBac = e.Level ?? "N/A",
                TongKhoaHoc = e.Course.Total,
                HoanThanh = e.Course.Completed,
                DangHoc = e.Course.InProgress,
                ThatBai = e.Course.Failed,
                TiLeHoanThanh = $"{e.CompletionRate:F2}%",
                TrungBinhTienDo = e.AvgProgress.HasValue ? $"{e.AvgProgress.Value:F2}%" : "N/A",
                ThoiGianHoc = FormatLearningTimeFromSeconds(e.LearningTime),
                DiemQuiz = e.QuizScore.HasValue ? $"{e.QuizScore.Value:F2}%" : "N/A",
                HoatDongCuoi = e.LastActivity.HasValue
                    ? e.LastActivity.Value.AddHours(7).ToString("dd/MM/yyyy HH:mm")
                    : "N/A",
                TrangThai = e.Status
            }).ToList();

            // Tạo Excel file
            using var stream = new MemoryStream();
            MiniExcel.SaveAs(stream, exportData);
            return stream.ToArray();
        }

        private string FormatLearningTimeFromSeconds(decimal totalSeconds)
        {
            var t = TimeSpan.FromSeconds((double)totalSeconds);

            if (t.TotalSeconds < 60)
                return $"{t.Seconds} giây";

            if (t.TotalMinutes < 60)
                return $"{t.TotalMinutes:F0} phút";

            // Giờ + phút
            if (t.Minutes > 0)
                return $"{(int)t.TotalHours} giờ {t.Minutes} phút";

            return $"{(int)t.TotalHours} giờ";
        }

        /// <summary>
        /// Generate a random password with uppercase, lowercase, numbers, and special characters
        /// </summary>
        private string GenerateRandomPassword(int length = 12)
        {
            const string uppercase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            const string lowercase = "abcdefghijklmnopqrstuvwxyz";
            const string numbers = "0123456789";
            const string special = "!@#$%^&*";
            const string allChars = uppercase + lowercase + numbers + special;

            var random = new Random();
            var password = new char[length];

            // Ensure at least one character from each category
            password[0] = uppercase[random.Next(uppercase.Length)];
            password[1] = lowercase[random.Next(lowercase.Length)];
            password[2] = numbers[random.Next(numbers.Length)];
            password[3] = special[random.Next(special.Length)];

            // Fill the rest with random characters
            for (int i = 4; i < length; i++)
            {
                password[i] = allChars[random.Next(allChars.Length)];
            }

            // Shuffle the password array
            for (int i = 0; i < length; i++)
            {
                var randomIndex = random.Next(i, length);
                (password[i], password[randomIndex]) = (password[randomIndex], password[i]);
            }

            return new string(password);
        }

        /// <summary>
        /// Validate if email domain is allowed (only @gmail.com and @skillup.com)
        /// </summary>
        private bool IsValidEmailDomain(string domain)
        {
            if (string.IsNullOrWhiteSpace(domain))
                return false;

            // Remove whitespace
            domain = domain.Trim().ToLowerInvariant();

            // Chỉ cho phép @gmail.com và @skillup.com
            var allowedDomains = new HashSet<string>
            {
                "gmail.com",
                "skillup.com"
            };

            return allowedDomains.Contains(domain);
        }
    }
}
