using SkillUp.Application.DTOs;

namespace SkillUp.Application.Services
{
    public interface IAuthService
    {
        Task<AuthResponse?> LoginAsync(string email, string password, string? ipAddress = null);
        Task<AuthResponse?> LoginWithGoogleAsync(string idToken, string? ipAddress = null);
        Task<InternalRefreshTokenResponse?> RefreshTokenAsync(string refreshToken, string? ipAddress = null);
        Task<bool> RevokeTokenAsync(string refreshToken, string? ipAddress = null);
        Task RevokeAllUserTokensAsync(int userId, string? ipAddress = null);
        Task<(bool Success, string Message)> ChangePasswordAsync(int userId, string oldPwd, string newPwd);
        Task<(bool Success, string Message)> ResetPasswordAsync(int userId, string newPwd);

        // Forgot Password flow
        Task<ForgotPasswordResponse> ForgotPasswordAsync(string email, string? ipAddress = null);
        Task<VerifyOtpResponse> VerifyOtpAsync(string email, string otp);
        Task<ResetPasswordResponse> ResetPasswordWithTokenAsync(string resetToken, string newPassword);
    }
}


