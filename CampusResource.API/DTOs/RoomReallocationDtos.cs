using System.ComponentModel.DataAnnotations;

namespace CampusResource.API.DTOs
{
    public class CreateRoomReallocationDto
    {
        [Range(1, int.MaxValue)]
        public int SourceRoomId { get; set; }

        [Range(1, int.MaxValue)]
        public int TargetRoomId { get; set; }

        [Required]
        [MaxLength(1000)]
        public string Reason { get; set; } = string.Empty;
    }

    public class ReviewRoomReallocationDto
    {
        [Required]
        public bool Approve { get; set; }

        [MaxLength(1000)]
        public string? ReviewNote { get; set; }
    }
}
