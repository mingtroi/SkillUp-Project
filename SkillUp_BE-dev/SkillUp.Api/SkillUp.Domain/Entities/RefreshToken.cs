using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class RefreshToken
    {
        [Key]
        public int TokenId { get; set; }
        
        [Required]
        public int UserId { get; set; }
        
        [Required]
        [MaxLength(500)]
        public string Token { get; set; } = string.Empty;
        
        [Required]
        public DateTime ExpiryTime { get; set; }
        
        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public bool IsRevoked { get; set; } = false;
        
        public DateTime? RevokedAt { get; set; }
        
        [MaxLength(45)]
        public string? CreatedByIp { get; set; }
        
        [MaxLength(45)]
        public string? RevokedByIp { get; set; }
        
        [MaxLength(500)]
        public string? ReplacedByToken { get; set; }

        // Navigation property
        public virtual User User { get; set; } = null!;
    }
}

