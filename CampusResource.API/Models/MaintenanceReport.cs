using System.ComponentModel.DataAnnotations;

namespace CampusResource.API.Models
{
    public class MaintenanceReport
    {
        public int MaintenanceReportId { get; set; }

        [Required]
        [MaxLength(2000)]
        public string Description { get; set; } = string.Empty;

        public decimal ExpectedRepairDurationHours { get; set; }

        public DateTime ExpectedCompletionDate { get; set; }

        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Reported";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? CompletedAt { get; set; }

        public int EquipmentId { get; set; }

        public Equipment? Equipment { get; set; }

        public int ReportedByUserId { get; set; }

        public AppUser? ReportedByUser { get; set; }

        public int? ApprovedByUserId { get; set; }

        public AppUser? ApprovedByUser { get; set; }
    }
}
