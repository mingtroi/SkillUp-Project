using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Google.Apis.Auth;
using SkillUp.Application.DTOs;
using SkillUp.Application.Interfaces;
using SkillUp.Domain.Entities;

namespace SkillUp.Application.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthService> _logger;
        private readonly IEmailService _emailService;

        public AuthService(IUnitOfWork unitOfWork, IConfiguration configuration, ILogger<AuthService> logger, IEmailService emailService)
        {
            _unitOfWork = unitOfWork;
            _configuration = configuration;
            _logger = logger;
            _emailService = emailService;
        }

        public async Task<AuthResponse?> LoginAsync(string email, string password, string? ipAddress = null)
        {
            try
        {
            var user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted);
                if (user == null)
                {
                    _logger.LogWarning("Login failed: User not found with email {Email}", email);
                    return null;
                }

            if (string.IsNullOrEmpty(user.PasswordHash) || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            {
                    _logger.LogWarning("Login failed: Invalid password for user {Email}", email);
                return null;
            }

                if (!user.Active)
                {
                    _logger.LogWarning("Login failed: User {Email} is inactive", email);
                    throw new UnauthorizedAccessException("Your account has been deactivated. Please contact administrator.");
            }

            var userRoles = await _unitOfWork.UserRoles.FindAsync(ur => ur.UserId == user.UserId);
            var roleNames = new List<string>();
            foreach (var ur in userRoles)
            {
                var role = await _unitOfWork.Roles.GetByIdAsync(ur.RoleId);
                if (role != null)
                {
                    roleNames.Add(role.Name);
                }
            }

                var (accessToken, accessTokenExpiry) = GenerateJwtToken(user.UserId.ToString(), user.Email, roleNames);
                var (refreshToken, refreshTokenExpiry) = await GenerateRefreshTokenAsync(user.UserId, ipAddress);

                _logger.LogInformation("User {Email} logged in successfully", email);

                return new AuthResponse(
                    accessToken,
                    refreshToken,
                    user.Email,
                    user.FullName,
                    roleNames.ToArray(),
                    accessTokenExpiry,
                    refreshTokenExpiry
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login for user {Email}", email);
                throw;
            }
        }

        public async Task<AuthResponse?> LoginWithGoogleAsync(string idToken, string? ipAddress = null)
        {
            try
        {
            var clientId = _configuration["Google:ClientId"] ?? _configuration["Google__ClientId"];
            if (string.IsNullOrWhiteSpace(clientId))
            {
                throw new InvalidOperationException("Google ClientId not configured");
            }

            var settings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = new[] { clientId }
            };

            GoogleJsonWebSignature.Payload payload;
            try
            {
                payload = await GoogleJsonWebSignature.ValidateAsync(idToken, settings);
            }
                catch (Exception ex)
            {
                    _logger.LogWarning(ex, "Google token validation failed");
                    throw new UnauthorizedAccessException("Invalid Google token");
            }

            var email = payload.Email;
            var name = payload.Name ?? payload.Email;

            var user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted);
                if (user == null)
                {
                    _logger.LogWarning("Google login failed: User {Email} not found in system", email);
                    throw new UnauthorizedAccessException("User not found. Please contact administrator to create your account.");
                }

                if (!user.Active)
                {
                    _logger.LogWarning("Google login failed: User {Email} is inactive", email);
                    throw new UnauthorizedAccessException("Your account has been deactivated. Please contact administrator.");
                }

                var userRoles = await _unitOfWork.UserRoles.FindAsync(ur => ur.UserId == user.UserId);
                var roleNames = new List<string>();
                foreach (var ur in userRoles)
                {
                    var role = await _unitOfWork.Roles.GetByIdAsync(ur.RoleId);
                    if (role != null)
                    {
                        roleNames.Add(role.Name);
                    }
                }

                var (accessToken, accessTokenExpiry) = GenerateJwtToken(user.UserId.ToString(), email, roleNames);
                var (refreshToken, refreshTokenExpiry) = await GenerateRefreshTokenAsync(user.UserId, ipAddress);

                _logger.LogInformation("User {Email} logged in with Google successfully", email);

                return new AuthResponse(
                    accessToken,
                    refreshToken,
                    email,
                    name,
                    roleNames.ToArray(),
                    accessTokenExpiry,
                    refreshTokenExpiry
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during Google login");
                throw;
            }
        }

        public async Task<InternalRefreshTokenResponse?> RefreshTokenAsync(string refreshToken, string? ipAddress = null)
        {
            try
            {
                var tokens = await _unitOfWork.RefreshTokens.FindAsync(rt => rt.Token == refreshToken);
                var token = tokens.FirstOrDefault();

                if (token == null || !IsRefreshTokenValid(token))
                {
                    _logger.LogWarning("Refresh token invalid or expired");
                    return null;
                }

                // Revoke old refresh token
                token.IsRevoked = true;
                token.RevokedAt = DateTime.UtcNow;
                token.RevokedByIp = ipAddress;

                var user = await _unitOfWork.Users.GetByIdAsync(token.UserId);
                if (user == null || !user.Active || user.IsDeleted)
                {
                    _logger.LogWarning("User not found or inactive for refresh token");
                    return null;
            }

            var userRoles = await _unitOfWork.UserRoles.FindAsync(ur => ur.UserId == user.UserId);
            var roleNames = new List<string>();
            foreach (var ur in userRoles)
            {
                var role = await _unitOfWork.Roles.GetByIdAsync(ur.RoleId);
                if (role != null)
                {
                    roleNames.Add(role.Name);
                }
            }

                // Generate new tokens
                var (newAccessToken, accessTokenExpiry) = GenerateJwtToken(user.UserId.ToString(), user.Email, roleNames);
                var (newRefreshToken, refreshTokenExpiry) = await GenerateRefreshTokenAsync(user.UserId, ipAddress);

                // Link old token to new token
                token.ReplacedByToken = newRefreshToken;

                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Refresh token renewed for user {UserId}", user.UserId);

                return new InternalRefreshTokenResponse(
                    newAccessToken,
                    newRefreshToken,
                    accessTokenExpiry,
                    refreshTokenExpiry
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing token");
                throw;
            }
        }

        public async Task<bool> RevokeTokenAsync(string refreshToken, string? ipAddress = null)
        {
            try
            {
                var tokens = await _unitOfWork.RefreshTokens.FindAsync(rt => rt.Token == refreshToken);
                var token = tokens.FirstOrDefault();

                if (token == null || token.IsRevoked)
                {
                    _logger.LogWarning("Refresh token not found or already revoked");
                    return false;
                }

                token.IsRevoked = true;
                token.RevokedAt = DateTime.UtcNow;
                token.RevokedByIp = ipAddress;

                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Refresh token revoked for user {UserId}", token.UserId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error revoking token");
                throw;
            }
        }

        public async Task RevokeAllUserTokensAsync(int userId, string? ipAddress = null)
        {
            try
            {
                var userTokens = await _unitOfWork.RefreshTokens.FindAsync(rt => rt.UserId == userId && !rt.IsRevoked);

                foreach (var token in userTokens)
                {
                    token.IsRevoked = true;
                    token.RevokedAt = DateTime.UtcNow;
                    token.RevokedByIp = ipAddress;
                }

                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("All refresh tokens revoked for user {UserId}", userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error revoking all user tokens for user {UserId}", userId);
                throw;
            }
        }

        public async Task<(bool Success, string Message)> ChangePasswordAsync(int userId, string oldPwd, string newPwd)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user == null || user.IsDeleted)
                return (false, "User không tồn tại");

            if (string.IsNullOrEmpty(user.PasswordHash))
                return (false, "Tài khoản này không có mật khẩu (SSO login)");

            if (!BCrypt.Net.BCrypt.Verify(oldPwd, user.PasswordHash))
                return (false, "Mật khẩu cũ không đúng");

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPwd);
            user.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.Users.UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync();

            return (true, "Đổi mật khẩu thành công");
        }

        public async Task<(bool Success, string Message)> ResetPasswordAsync(int userId, string newPwd)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user == null || user.IsDeleted)
                return (false, "User không tồn tại");

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPwd);
            user.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.Users.UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync();

            return (true, "Đặt lại mật khẩu thành công");
        }

        public async Task<ForgotPasswordResponse> ForgotPasswordAsync(string email, string? ipAddress = null)
        {
            try
            {
                var user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted);
                if (user == null)
                {
                    _logger.LogWarning("Forgot password failed: User {Email} not found", email);
                    throw new UnauthorizedAccessException("Email not found in system");
                }

                if (!user.Active)
                {
                    _logger.LogWarning("Forgot password failed: User {Email} is inactive", email);
                    throw new UnauthorizedAccessException("Your account has been deactivated. Please contact administrator.");
                }

                // Generate 6-digit OTP
                var random = new Random();
                var otp = random.Next(100000, 999999).ToString();

                // OTP expires in 5 minutes
                var otpExpiryTime = DateTime.UtcNow.AddMinutes(5);

                // Invalidate any existing OTPs for this user
                var existingOtps = await _unitOfWork.PasswordResetOtps.FindAsync(p =>
                    p.UserId == user.UserId && !p.IsUsed);
                foreach (var existingOtp in existingOtps)
                {
                    existingOtp.IsUsed = true;
                    existingOtp.UsedAt = DateTime.UtcNow;
                    await _unitOfWork.PasswordResetOtps.UpdateAsync(existingOtp);
                }

                // Create new OTP record
                var passwordResetOtp = new PasswordResetOtp
                {
                    UserId = user.UserId,
                    Email = email,
                    Otp = otp,
                    OtpExpiryTime = otpExpiryTime,
                    CreatedByIp = ipAddress,
                    IsVerified = false,
                    IsUsed = false
                };

                await _unitOfWork.PasswordResetOtps.AddAsync(passwordResetOtp);
                await _unitOfWork.SaveChangesAsync();

                // Send OTP via email
                try
                {
                    await _emailService.SendOtpEmailAsync(email, otp, user.FullName);
                    _logger.LogInformation("OTP email sent successfully to {Email}", email);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send OTP email to {Email}, but OTP was saved to database", email);
                    // Continue even if email fails - OTP is still valid in database
                }

                return new ForgotPasswordResponse(
                    "OTP sent to your email. Please check your inbox.",
                    300 // 5 minutes in seconds
                );
            }
            catch (UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during forgot password for {Email}", email);
                throw new Exception("An error occurred while processing forgot password request");
            }
        }

        public async Task<VerifyOtpResponse> VerifyOtpAsync(string email, string otp)
        {
            try
            {
                var otpRecord = await _unitOfWork.PasswordResetOtps
                    .FirstOrDefaultAsync(p =>
                        p.Email == email &&
                        p.Otp == otp &&
                        !p.IsUsed);

                if (otpRecord == null)
                {
                    _logger.LogWarning("OTP verification failed: Invalid OTP for {Email}", email);
                    throw new UnauthorizedAccessException("Invalid OTP");
                }

                if (otpRecord.IsVerified)
                {
                    _logger.LogWarning("OTP verification failed: OTP already verified for {Email}", email);
                    throw new UnauthorizedAccessException("OTP already verified");
                }

                if (otpRecord.OtpExpiryTime < DateTime.UtcNow)
                {
                    _logger.LogWarning("OTP verification failed: OTP expired for {Email}", email);
                    throw new UnauthorizedAccessException("OTP has expired. Please request a new one.");
                }

                // Generate reset token
                var resetToken = GenerateResetToken();
                var resetTokenExpiry = DateTime.UtcNow.AddMinutes(15); // Reset token valid for 15 minutes

                otpRecord.IsVerified = true;
                otpRecord.VerifiedAt = DateTime.UtcNow;
                otpRecord.ResetToken = resetToken;
                otpRecord.ResetTokenExpiryTime = resetTokenExpiry;

                await _unitOfWork.PasswordResetOtps.UpdateAsync(otpRecord);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("OTP verified for user {Email}", email);

                return new VerifyOtpResponse(
                    "OTP verified successfully. You can now reset your password.",
                    resetToken
                );
            }
            catch (UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during OTP verification for {Email}", email);
                throw new Exception("An error occurred while verifying OTP");
            }
        }

        public async Task<ResetPasswordResponse> ResetPasswordWithTokenAsync(string resetToken, string newPassword)
        {
            try
            {
                var otpRecord = await _unitOfWork.PasswordResetOtps
                    .FirstOrDefaultAsync(p =>
                        p.ResetToken == resetToken &&
                        p.IsVerified &&
                        !p.IsUsed);

                if (otpRecord == null)
                {
                    _logger.LogWarning("Password reset failed: Invalid reset token");
                    throw new UnauthorizedAccessException("Invalid reset token");
                }

                if (otpRecord.ResetTokenExpiryTime == null || otpRecord.ResetTokenExpiryTime < DateTime.UtcNow)
                {
                    _logger.LogWarning("Password reset failed: Reset token expired");
                    throw new UnauthorizedAccessException("Reset token has expired. Please request a new OTP.");
                }

                // Get user and update password
                var user = await _unitOfWork.Users.GetByIdAsync(otpRecord.UserId);
                if (user == null || user.IsDeleted)
                {
                    _logger.LogWarning("Password reset failed: User not found for userId {UserId}", otpRecord.UserId);
                    throw new UnauthorizedAccessException("User not found");
                }

                if (!user.Active)
                {
                    _logger.LogWarning("Password reset failed: User {UserId} is inactive", otpRecord.UserId);
                    throw new UnauthorizedAccessException("Your account has been deactivated. Please contact administrator.");
                }

                // Update password
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
                user.UpdatedAt = DateTime.UtcNow;

                await _unitOfWork.Users.UpdateAsync(user);

                // Mark reset token as used
                otpRecord.IsUsed = true;
                otpRecord.UsedAt = DateTime.UtcNow;
                await _unitOfWork.PasswordResetOtps.UpdateAsync(otpRecord);

                // Revoke all refresh tokens for security
                await RevokeAllUserTokensAsync(user.UserId, null);

                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Password reset successfully for user {UserId}", user.UserId);

                return new ResetPasswordResponse("Password reset successfully. Please login with your new password.");
            }
            catch (UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during password reset");
                throw new Exception("An error occurred while resetting password");
            }
        }

        #region Private Helper Methods

        private (string token, DateTime expiry) GenerateJwtToken(string userId, string email, List<string> roles)
        {
            var jwtSection = _configuration.GetSection("Jwt");
            var secret = jwtSection["Secret"]!;
            var issuer = jwtSection["Issuer"];
            var audience = jwtSection["Audience"];
            var expiresMinutes = int.TryParse(jwtSection["ExpiresMinutes"], out var minutes) ? minutes : 60;

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, userId),
                new Claim(JwtRegisteredClaimNames.Email, email),
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Email, email)
            };

            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var expiry = DateTime.UtcNow.AddMinutes(expiresMinutes);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: expiry,
                signingCredentials: creds
            );

            return (new JwtSecurityTokenHandler().WriteToken(token), expiry);
        }

        private async Task<(string token, DateTime expiry)> GenerateRefreshTokenAsync(int userId, string? ipAddress)
        {
            var refreshTokenExpireDays = int.TryParse(_configuration["Jwt:RefreshTokenExpireDays"], out var days) ? days : 7;
            
            var randomBytes = new byte[64];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomBytes);
            var token = Convert.ToBase64String(randomBytes);

            // Ensure token is unique
            var existingTokens = await _unitOfWork.RefreshTokens.FindAsync(rt => rt.Token == token);
            if (existingTokens.Any())
            {
                return await GenerateRefreshTokenAsync(userId, ipAddress); // Recursive call if duplicate
            }

            var expiry = DateTime.UtcNow.AddDays(refreshTokenExpireDays);

            var refreshToken = new RefreshToken
            {
                UserId = userId,
                Token = token,
                ExpiryTime = expiry,
                CreatedAt = DateTime.UtcNow,
                CreatedByIp = ipAddress
            };

            await _unitOfWork.RefreshTokens.AddAsync(refreshToken);
            await _unitOfWork.SaveChangesAsync();

            return (token, expiry);
        }

        private bool IsRefreshTokenValid(RefreshToken token)
        {
            if (token.IsRevoked)
            {
                _logger.LogWarning("Refresh token is revoked");
                return false;
            }

            if (token.ExpiryTime < DateTime.UtcNow)
            {
                _logger.LogWarning("Refresh token is expired");
                return false;
            }

            return true;
        }

        private string GenerateResetToken()
        {
            var randomBytes = new byte[64];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomBytes);
            return Convert.ToBase64String(randomBytes);
        }

        #endregion
    }
}
