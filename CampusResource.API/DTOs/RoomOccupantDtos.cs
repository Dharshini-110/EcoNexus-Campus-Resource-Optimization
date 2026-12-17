using System.ComponentModel.DataAnnotations;

namespace CampusResource.API.DTOs
{
    public class RoomOccupantDto
    {
        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string CampusId { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Department { get; set; } = string.Empty;
    }
}
