using System.ComponentModel.DataAnnotations;

namespace CampusResource.API.Models
{
    public class PasswordResetToken
    {
        public int PasswordResetTokenId { get; set; }

        public int AppUserId { get; set; }

        [Required]
        [MaxLength(500)]
        public string TokenHash { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime ExpiresAt { get; set; }

        public DateTime? UsedAt { get; set; }

        public AppUser? AppUser { get; set; }
    }
}
