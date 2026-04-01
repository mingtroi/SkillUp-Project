namespace SkillUp.Application.DTOs
{
    public record GoogleLoginRequest(string IdToken);
    
    // Internal response with both access token and refresh token (for service layer)
    public record AuthResponse(
        string AccessToken, 
        string RefreshToken, 
        string Email, 
        string FullName, 
        string[] Roles,
        DateTime AccessTokenExpiry,
        DateTime RefreshTokenExpiry
    );

    // Public response for login - refresh token is in HTTP-only cookie, not in body
    public record LoginResponse(
        string AccessToken,
        string Email,
        string FullName,
        string[] Roles,
        DateTime AccessTokenExpiry
    );

    // Request for refreshing access token (optional - can use cookie instead)
    public record RefreshTokenRequest(string? RefreshToken);

    // Internal response for service layer (includes refresh token for cookie setting)
    // Made public because it's used in public interface IAuthService
    public record InternalRefreshTokenResponse(
        string AccessToken,
        string RefreshToken,
        DateTime AccessTokenExpiry,
        DateTime RefreshTokenExpiry
    );

    // Public response for token refresh - refresh token is in HTTP-only cookie, not in body
    public record RefreshTokenResponse(
        string AccessToken,
        DateTime AccessTokenExpiry
    );

    // Request for revoking refresh token (optional - can use cookie instead)
    public record RevokeTokenRequest(string? RefreshToken);

    public class ChangePasswordDto
    {
        public string OldPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    // Forgot Password DTOs
    public record ForgotPasswordRequest(string Email);

    public record ForgotPasswordResponse(string Message, int ExpiresIn);

    public record VerifyOtpRequest(string Email, string Otp);

    public record VerifyOtpResponse(string Message, string ResetToken);

    public record ResetPasswordRequest(string ResetToken, string NewPassword);

    public record ResetPasswordResponse(string Message);
}


