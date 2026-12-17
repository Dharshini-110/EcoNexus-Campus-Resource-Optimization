namespace CampusResource.API.Models
{
    public class Department
    {
        public int DepartmentId { get; set; }

        public string DepartmentName { get; set; } = string.Empty;

        public string DepartmentCode { get; set; } = string.Empty;

        public string? Description { get; set; }

        public ICollection<Building> Buildings { get; set; }
            = new List<Building>();

        public ICollection<Room> Rooms { get; set; }
            = new List<Room>();
    }
}
