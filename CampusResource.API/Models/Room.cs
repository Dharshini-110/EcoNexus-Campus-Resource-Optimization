namespace CampusResource.API.Models
{
    public class Room
    {
        public int RoomId { get; set; }

        public string RoomName { get; set; } = string.Empty;

        public string RoomType { get; set; } = string.Empty;

        public int Capacity { get; set; }

        public int CurrentOccupancy { get; set; }

        public int UnrecordedOccupancy { get; set; }

        public bool IsOccupied { get; set; }

        public int BuildingId { get; set; }

        public Building? Building { get; set; }

        public int DepartmentId { get; set; }

        public Department? Department { get; set; }

        public ICollection<Equipment> Equipment { get; set; }
            = new List<Equipment>();

        public ICollection<EnergyRecord> EnergyRecords { get; set; }
            = new List<EnergyRecord>();

        public ICollection<RoomOccupant> Occupants { get; set; }
            = new List<RoomOccupant>();
    }
}
