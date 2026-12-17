using System.ComponentModel.DataAnnotations;

namespace CampusResource.API.DTOs
{
    public class CreateMaintenanceReportDto
    {
        [Range(1, int.MaxValue)]
        public int EquipmentId { get; set; }

        [Required]
        [MaxLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.25", "10000")]
        public decimal ExpectedRepairDurationHours { get; set; }

        public DateOnly ExpectedCompletionDate { get; set; }
    }

    public class UpdateMaintenanceStatusDto
    {
        [Required]
        public string Status { get; set; } = string.Empty;
    }
}
