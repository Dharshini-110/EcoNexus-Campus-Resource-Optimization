namespace CampusResource.API.Models
{
public class Alert
{
public int AlertId { get; set; }


    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Severity { get; set; } = "Warning";

    public string Category { get; set; } = string.Empty;

    public string Status { get; set; } = "Open";

    public string SourceType { get; set; } = string.Empty;

    public int SourceId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}


}
