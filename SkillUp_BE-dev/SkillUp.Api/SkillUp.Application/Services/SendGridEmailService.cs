using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace SkillUp.Application.Services
{
    public class SendGridEmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<SendGridEmailService> _logger;
        private readonly string _apiKey;
        private readonly string _fromEmail;
        private readonly string _fromName;

        public SendGridEmailService(IConfiguration configuration, ILogger<SendGridEmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
            _apiKey = _configuration["SendGrid:ApiKey"] ?? throw new InvalidOperationException("SendGrid API Key not configured");
            _fromEmail = _configuration["SendGrid:FromEmail"] ?? "noreply@skillup.com";
            _fromName = _configuration["SendGrid:FromName"] ?? "SkillUp LMS";
        }

        public async Task SendOtpEmailAsync(string toEmail, string otp, string userName)
        {
            var subject = "Your Password Reset OTP - SkillUp";
            var htmlContent = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background-color: #4F46E5; color: white; padding: 20px; text-align: center; border-radius: 5px 5px 0 0; }}
        .content {{ background-color: #f9f9f9; padding: 30px; border: 1px solid #ddd; border-radius: 0 0 5px 5px; }}
        .otp-box {{ background-color: #4F46E5; color: white; font-size: 32px; font-weight: bold; text-align: center; padding: 20px; margin: 20px 0; border-radius: 5px; letter-spacing: 5px; }}
        .warning {{ background-color: #FFF3CD; border-left: 4px solid #FFC107; padding: 15px; margin: 20px 0; }}
        .footer {{ text-align: center; margin-top: 20px; color: #666; font-size: 12px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Password Reset Request</h1>
        </div>
        <div class='content'>
            <p>Hello <strong>{userName}</strong>,</p>
            <p>You have requested to reset your password for your SkillUp account.</p>
            <p>Your One-Time Password (OTP) is:</p>
            <div class='otp-box'>{otp}</div>
            <p><strong>This OTP will expire in 5 minutes.</strong></p>
            <div class='warning'>
                ⚠️ <strong>Security Notice:</strong> If you did not request this password reset, please ignore this email and contact our support team immediately.
            </div>
            <p>Best regards,<br>The SkillUp Team</p>
        </div>
        <div class='footer'>
            <p>This is an automated email. Please do not reply to this message.</p>
            <p>&copy; 2025 SkillUp LMS. All rights reserved.</p>
        </div>
    </div>
</body>
</html>";

            await SendEmailAsync(toEmail, subject, htmlContent);
        }

        public async Task SendWelcomeEmailAsync(string toEmail, string userName)
        {
            var subject = "Welcome to SkillUp!";
            var htmlContent = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background-color: #4F46E5; color: white; padding: 20px; text-align: center; border-radius: 5px 5px 0 0; }}
        .content {{ background-color: #f9f9f9; padding: 30px; border: 1px solid #ddd; border-radius: 0 0 5px 5px; }}
        .button {{ background-color: #4F46E5; color: white; padding: 12px 30px; text-decoration: none; display: inline-block; border-radius: 5px; margin: 20px 0; }}
        .footer {{ text-align: center; margin-top: 20px; color: #666; font-size: 12px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Welcome to SkillUp!</h1>
        </div>
        <div class='content'>
            <p>Hello <strong>{userName}</strong>,</p>
            <p>Welcome to SkillUp Learning Management System! We're excited to have you on board.</p>
            <p>You can now access all available courses and start your learning journey.</p>
            <p>Best regards,<br>The SkillUp Team</p>
        </div>
        <div class='footer'>
            <p>&copy; 2025 SkillUp LMS. All rights reserved.</p>
        </div>
    </div>
</body>
</html>";

            await SendEmailAsync(toEmail, subject, htmlContent);
        }

        public async Task SendAccountCreatedEmailAsync(string toEmail, string userName, string temporaryPassword)
        {
            var subject = "Chào mừng bạn đến với SkillUp!";
            var htmlContent = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background-color: #4F46E5; color: white; padding: 20px; text-align: center; border-radius: 5px 5px 0 0; }}
        .content {{ background-color: #f9f9f9; padding: 30px; border: 1px solid #ddd; border-radius: 0 0 5px 5px; }}
        .password-box {{ background-color: #4F46E5; color: white; font-size: 24px; font-weight: bold; text-align: center; padding: 20px; margin: 20px 0; border-radius: 5px; letter-spacing: 3px; font-family: 'Courier New', monospace; }}
        .warning {{ background-color: #FFF3CD; border-left: 4px solid #FFC107; padding: 15px; margin: 20px 0; }}
        .info {{ background-color: #D1ECF1; border-left: 4px solid #0C5460; padding: 15px; margin: 20px 0; }}
        .footer {{ text-align: center; margin-top: 20px; color: #666; font-size: 12px; }}
        .button {{ background-color: #4F46E5; color: white; padding: 12px 30px; text-decoration: none; display: inline-block; border-radius: 5px; margin: 20px 0; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Chào mừng đến với SkillUp!</h1>
        </div>
        <div class='content'>
            <p>Xin chào <strong>{userName}</strong>,</p>
            <p>Bạn đã được thêm vào dự án SkillUp của chúng tôi!</p>
            <p>Chúng tôi rất vui mừng được chào đón bạn tham gia hệ thống quản lý học tập SkillUp.</p>
            
            <div class='info'>
                <p><strong>Thông tin đăng nhập của bạn:</strong></p>
                <p>Email: <strong>{toEmail}</strong></p>
                <p>Mật khẩu tạm thời:</p>
            </div>
            
            <div class='password-box'>{temporaryPassword}</div>
            
            <div class='warning'>
                ⚠️ <strong>Lưu ý bảo mật:</strong> Vui lòng đổi mật khẩu ngay sau khi đăng nhập lần đầu để bảo vệ tài khoản của bạn.
            </div>
            
            <p>Bạn có thể đăng nhập vào hệ thống tại: <a href='http://localhost:4200/login' style='color: #4F46E5;'>http://localhost:4200/login</a></p>
            
            <p>Chúc bạn có trải nghiệm học tập tuyệt vời!</p>
            <p>Trân trọng,<br>Đội ngũ SkillUp</p>
        </div>
        <div class='footer'>
            <p>Đây là email tự động. Vui lòng không trả lời email này.</p>
            <p>&copy; 2025 SkillUp LMS. All rights reserved.</p>
        </div>
    </div>
</body>
</html>";

            await SendEmailAsync(toEmail, subject, htmlContent);
        }

        public async Task SendEmailAsync(string toEmail, string subject, string htmlContent)
        {
            try
            {
                var client = new SendGridClient(_apiKey);
                var from = new EmailAddress(_fromEmail, _fromName);
                var to = new EmailAddress(toEmail);
                var msg = MailHelper.CreateSingleEmail(from, to, subject, null, htmlContent);

                var response = await client.SendEmailAsync(msg);

                if (response.StatusCode == System.Net.HttpStatusCode.OK ||
                    response.StatusCode == System.Net.HttpStatusCode.Accepted)
                {
                    _logger.LogInformation("Email sent successfully to {Email}", toEmail);
                }
                else
                {
                    var body = await response.Body.ReadAsStringAsync();
                    _logger.LogError("Failed to send email to {Email}. Status: {Status}, Body: {Body}",
                        toEmail, response.StatusCode, body);
                    throw new Exception($"Failed to send email. Status: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending email to {Email}", toEmail);
                throw;
            }
        }
    }
}
