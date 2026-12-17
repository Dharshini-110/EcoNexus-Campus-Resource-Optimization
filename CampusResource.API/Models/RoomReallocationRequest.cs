using System.ComponentModel.DataAnnotations;

namespace CampusResource.API.Models
{
    public class RoomReallocationRequest
    {
        public int RoomReallocationRequestId { get; set; }

        public int SourceRoomId { get; set; }

        public Room? SourceRoom { get; set; }

        public int TargetRoomId { get; set; }

        public Room? TargetRoom { get; set; }

        public int RequestedByUserId { get; set; }

        public AppUser? RequestedByUser { get; set; }

        public int? ReviewedByUserId { get; set; }

        public AppUser? ReviewedByUser { get; set; }

        public int RequestedOccupants { get; set; }

        [Required]
        [MaxLength(1000)]
        public string Reason { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Pending";

        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ReviewedAt { get; set; }

        [MaxLength(1000)]
        public string? ReviewNote { get; set; }
    }
}
