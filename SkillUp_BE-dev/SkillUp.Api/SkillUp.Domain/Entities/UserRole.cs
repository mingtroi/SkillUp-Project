using System.ComponentModel.DataAnnotations;

namespace SkillUp.Domain.Entities
{
    public class UserRole
    {
        [Key]
        public int UserId { get; set; }
        
        [Key]
        public int RoleId { get; set; }

        // Navigation properties
        public virtual User User { get; set; } = null!;
        public virtual Role Role { get; set; } = null!;
    }
}
