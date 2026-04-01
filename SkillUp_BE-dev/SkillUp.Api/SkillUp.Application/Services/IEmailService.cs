namespace SkillUp.Application.Services
{
    public interface IEmailService
    {
        /// <summary>
        /// Send OTP email for password reset
        /// </summary>
        Task SendOtpEmailAsync(string toEmail, string otp, string userName);

        /// <summary>
        /// Send welcome email to new user
        /// </summary>
        Task SendWelcomeEmailAsync(string toEmail, string userName);

        /// <summary>
        /// Send generic email
        /// </summary>
        Task SendEmailAsync(string toEmail, string subject, string htmlContent);

        /// <summary>
        /// Send account created email with temporary password
        /// </summary>
        Task SendAccountCreatedEmailAsync(string toEmail, string userName, string temporaryPassword);
    }
}
