using System.ComponentModel.DataAnnotations;

namespace CampusResource.API.Models
{
    public class RoomOccupant
    {
        public int RoomOccupantId { get; set; }

        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string CampusId { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Department { get; set; } = string.Empty;

        public int RoomId { get; set; }

        public Room? Room { get; set; }

        public bool IsPresent { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? LeftAt { get; set; }
    }
}
