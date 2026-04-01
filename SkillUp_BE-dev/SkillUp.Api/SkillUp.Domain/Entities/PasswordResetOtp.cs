using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SkillUp.Domain.Entities
{
    public class PasswordResetOtp
    {
        [Key]
        public int PasswordResetOtpId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        [MaxLength(6)]
        public string Otp { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Reset token generated after OTP verification
        /// </summary>
        [MaxLength(500)]
        public string? ResetToken { get; set; }

        /// <summary>
        /// OTP expiry time (5-10 minutes after creation)
        /// </summary>
        [Required]
        public DateTime OtpExpiryTime { get; set; }

        /// <summary>
        /// Reset token expiry time (15 minutes after OTP verification)
        /// </summary>
        public DateTime? ResetTokenExpiryTime { get; set; }

        /// <summary>
        /// Whether the OTP has been verified
        /// </summary>
        public bool IsVerified { get; set; } = false;

        /// <summary>
        /// Whether the reset token has been used
        /// </summary>
        public bool IsUsed { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? VerifiedAt { get; set; }

        public DateTime? UsedAt { get; set; }

        [MaxLength(50)]
        public string? CreatedByIp { get; set; }

        // Navigation property
        [ForeignKey(nameof(UserId))]
        public User User { get; set; } = null!;
    }
}
