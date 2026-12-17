namespace CampusResource.API.Models
{
    public class Equipment
    {
        public int EquipmentId { get; set; }

        public string EquipmentName { get; set; } = string.Empty;

        public string EquipmentType { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public double PowerRatingWatts { get; set; }

        public bool IsOperational { get; set; } = true;

        public bool IsSwitchedOn { get; set; }

        public int RoomId { get; set; }

        public Room? Room { get; set; }
    }
}
