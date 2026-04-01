using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillUp.Application.Services;
using SkillUp.Application.DTOs;
using System.Security.Claims;

namespace SkillUp.Api.Controllers
{
    /// <summary>
    /// Authentication
    /// APIs for user authentication and authorization
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Authentication")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        public record LoginRequest(string Email, string Password);

        /// <summary>
        /// Login
        /// </summary>
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            try
            {
                var ipAddress = GetIpAddress();
                var result = await _authService.LoginAsync(request.Email, request.Password, ipAddress);

                if (result == null)
                {
                    return Unauthorized(new { message = "Invalid email or password" });
                }

                // Set refresh token as HTTP-only cookie (JavaScript cannot access it)
                SetRefreshTokenCookie(result.RefreshToken, result.RefreshTokenExpiry);

                // Return response without refresh token (refresh token is in HTTP-only cookie only)
                var loginResponse = new LoginResponse(
                    result.AccessToken,
                    result.Email,
                    result.FullName,
                    result.Roles,
                    result.AccessTokenExpiry
                );

                return Ok(loginResponse);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred during login" });
            }
        }

        /// <summary>
        /// Login with Google
        /// </summary>
        [HttpPost("google")]
        public async Task<ActionResult<LoginResponse>> LoginWithGoogle([FromBody] GoogleLoginRequest request)
        {
            try
            {
                var ipAddress = GetIpAddress();
                var result = await _authService.LoginWithGoogleAsync(request.IdToken, ipAddress);

                if (result == null)
                {
                    return Unauthorized(new { message = "Invalid Google token or user not found" });
                }

                // Set refresh token as HTTP-only cookie (JavaScript cannot access it)
                SetRefreshTokenCookie(result.RefreshToken, result.RefreshTokenExpiry);

                // Return response without refresh token (refresh token is in HTTP-only cookie only)
                var loginResponse = new LoginResponse(
                    result.AccessToken,
                    result.Email,
                    result.FullName,
                    result.Roles,
                    result.AccessTokenExpiry
                );

                return Ok(loginResponse);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred during Google login" });
            }
        }
        /// <summary>
        /// Change password for current authenticated user
        /// </summary>
        [HttpPut("me/change-password")]
        [Authorize]
        public async Task<IActionResult> ChangeMyPassword([FromBody] ChangePasswordDto dto)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

                var result = await _authService.ChangePasswordAsync(userId, dto.OldPassword, dto.NewPassword);

                if (!result.Success)
                    return BadRequest(new { message = result.Message });

                return Ok(new { message = result.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while changing password" });
            }
        }

        /// <summary>
        /// Refresh token
        /// </summary>
        [HttpPost("refresh-token")]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest? request)
        {
            // Try to get refresh token from cookie first (recommended), then from body (for backward compatibility)
            var refreshToken = Request.Cookies["refreshToken"] ?? request?.RefreshToken;

            if (string.IsNullOrEmpty(refreshToken))
            {
                return BadRequest(new { message = "Refresh token is required" });
            }

            var ipAddress = GetIpAddress();
            var result = await _authService.RefreshTokenAsync(refreshToken, ipAddress);

            if (result == null)
            {
                return Unauthorized(new { message = "Invalid or expired refresh token" });
            }

            // Set new refresh token as HTTP-only cookie (JavaScript cannot access it)
            SetRefreshTokenCookie(result.RefreshToken, result.RefreshTokenExpiry);

            // Return response without refresh token (refresh token is in HTTP-only cookie only)
            var refreshResponse = new RefreshTokenResponse(
                result.AccessToken,
                result.AccessTokenExpiry
            );

            return Ok(refreshResponse);
        }

        [HttpPost("refresh-token-only")]
        public async Task<IActionResult> RefreshTokenOnly()
        {
            // Try to get refresh token from cookie first (recommended), then from body (for backward compatibility)
            var refreshToken = Request.Cookies["refreshToken"];
            var to = Request.Cookies;

            foreach (var cookie in Request.Cookies)
            {
                Console.WriteLine($"{cookie.Key} = {cookie.Value}");
            }

            if (string.IsNullOrEmpty(refreshToken))
            {
                return BadRequest(new { message = "Refresh token is required" });
            }

            var ipAddress = GetIpAddress();
            var result = await _authService.RefreshTokenAsync(refreshToken, ipAddress);

            if (result == null)
            {
                return Unauthorized(new { message = "Invalid or expired refresh token" });
            }

            // Set new refresh token as HTTP-only cookie (JavaScript cannot access it)
            SetRefreshTokenCookie(result.RefreshToken, result.RefreshTokenExpiry);

            // Return response without refresh token (refresh token is in HTTP-only cookie only)
            var refreshResponse = new RefreshTokenResponse(
                result.AccessToken,
                result.AccessTokenExpiry
            );

            return Ok(refreshResponse);
        }

        /// <summary>
        /// Logout
        /// </summary>
        [HttpPost("revoke-token")]
        [Authorize]
        public async Task<IActionResult> RevokeToken([FromBody] RevokeTokenRequest? request)
        {
            // Try to get refresh token from body first, then from cookie
            var refreshToken = request?.RefreshToken ?? Request.Cookies["refreshToken"];

            if (string.IsNullOrEmpty(refreshToken))
            {
                return BadRequest(new { message = "Refresh token is required" });
            }

            var ipAddress = GetIpAddress();
            var success = await _authService.RevokeTokenAsync(refreshToken, ipAddress);

            if (!success)
            {
                return BadRequest(new { message = "Invalid refresh token" });
            }

            // Clear cookie if exists
            Response.Cookies.Delete("refreshToken");

            return Ok(new { message = "Token revoked successfully" });
        }

        /// <summary>
        /// Logout all devices
        /// </summary>
        [HttpPost("logout-all")]
        [Authorize]
        public async Task<IActionResult> LogoutAll()
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Invalid user" });
            }

            var ipAddress = GetIpAddress();
            await _authService.RevokeAllUserTokensAsync(userId, ipAddress);

            // Clear cookie if exists
            Response.Cookies.Delete("refreshToken");

            return Ok(new { message = "Logged out from all devices successfully" });
        }

        /// <summary>
        /// Step 1: Forgot Password - Send OTP to email
        /// </summary>
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            try
            {
                var ipAddress = GetIpAddress();
                var result = await _authService.ForgotPasswordAsync(request.Email, ipAddress);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        /// <summary>
        /// Step 2: Verify OTP and get reset token
        /// </summary>
        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest request)
        {
            try
            {
                var result = await _authService.VerifyOtpAsync(request.Email, request.Otp);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        /// <summary>
        /// Step 3: Reset password with reset token
        /// </summary>
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            try
            {
                var result = await _authService.ResetPasswordWithTokenAsync(request.ResetToken, request.NewPassword);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        #region Helper Methods

        private string? GetIpAddress()
        {
            // Get IP address from headers (if behind proxy/load balancer)
            if (Request.Headers.ContainsKey("X-Forwarded-For"))
            {
                return Request.Headers["X-Forwarded-For"].ToString().Split(',')[0].Trim();
            }
            
            return HttpContext.Connection.RemoteIpAddress?.ToString();
        }

        private void SetRefreshTokenCookie(string refreshToken, DateTime expiry)
        {
            // Determine if we're in production (HTTPS) or development (HTTP)
            var isProduction = Request.IsHttps;
            var isLocalhost = Request.Host.Host == "localhost" || Request.Host.Host == "127.0.0.1";
            
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Expires = expiry,
                Path = "/"
            };

            // For cross-site cookies (Angular on different port), we need SameSite = None
            // Modern browsers (Chrome 80+) require Secure = true when SameSite = None
            // However, Chrome allows SameSite = None with Secure = false on localhost for development
            if (isLocalhost && !isProduction)
            {
                // Development: Allow SameSite = None with Secure = false on localhost
                // This works in Chrome for localhost only
                cookieOptions.Secure = false;
                cookieOptions.SameSite = SameSiteMode.None;
            }
            else
            {
                // Production: Must use Secure = true with SameSite = None
                cookieOptions.Secure = true;
                cookieOptions.SameSite = SameSiteMode.None;
            }

            Response.Cookies.Append("refreshToken", refreshToken, cookieOptions);
        }

        #endregion
    }
}
