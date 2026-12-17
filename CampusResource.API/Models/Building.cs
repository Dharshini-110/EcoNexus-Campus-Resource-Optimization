namespace CampusResource.API.Models
{
    public class Building
    {
        public int BuildingId { get; set; }

        public string BuildingName { get; set; } = string.Empty;

        public string BuildingCode { get; set; } = string.Empty;

        public int DepartmentId { get; set; }

        public Department? Department { get; set; }

        public ICollection<Room> Rooms { get; set; }
            = new List<Room>();
    }
}
