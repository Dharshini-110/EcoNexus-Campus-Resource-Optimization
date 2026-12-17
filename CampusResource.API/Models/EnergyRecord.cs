namespace CampusResource.API.Models
{
    public class EnergyRecord
    {
        public int EnergyRecordId { get; set; }

        public double EnergyConsumedKWh { get; set; }

        public decimal Cost { get; set; }

        public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

        public string DataSource { get; set; } = "Manual";

        public int RoomId { get; set; }

        public Room? Room { get; set; }
    }
}
