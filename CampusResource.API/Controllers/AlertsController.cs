using CampusResource.API.Data;
using CampusResource.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusResource.API.Controllers
{
[ApiController]
[Route("api/[controller]")]
public class AlertsController : ControllerBase
{
private readonly CampusDbContext _context;

    public AlertsController(CampusDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAlerts()
    {
        var alerts = await _context.Alerts
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        return Ok(alerts);
    }

    [HttpPost]
    public async Task<IActionResult> CreateAlert(AlertRequest request)
    {
        var exists = await _context.Alerts.AnyAsync(a =>
            a.SourceType == request.SourceType &&
            a.SourceId == request.SourceId &&
            a.Status != "Resolved");

        if (exists)
            return Ok(new { message = "An active alert already exists." });

        var alert = new Alert
        {
            Title = request.Title,
            Description = request.Description,
            Severity = request.Severity,
            Category = request.Category,
            SourceType = request.SourceType,
            SourceId = request.SourceId,
            Status = "Open",
            CreatedAt = DateTime.UtcNow
        };

        _context.Alerts.Add(alert);
        await _context.SaveChangesAsync();

        return Ok(alert);
    }

    [HttpPut("{id}/acknowledge")]
    public async Task<IActionResult> AcknowledgeAlert(int id)
    {
        var alert = await _context.Alerts.FindAsync(id);

        if (alert == null)
            return NotFound(new { message = "Alert not found." });

        if (alert.Status == "Open")
        {
            alert.Status = "Acknowledged";
            await _context.SaveChangesAsync();
        }

        return Ok(alert);
    }

    [HttpPut("{id}/resolve")]
    public async Task<IActionResult> ResolveAlert(int id)
    {
        var alert = await _context.Alerts.FindAsync(id);

        if (alert == null)
            return NotFound(new { message = "Alert not found." });

        alert.Status = "Resolved";
        await _context.SaveChangesAsync();

        return Ok(alert);
    }
}

public class AlertRequest
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Severity { get; set; } = "Warning";
    public string Category { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public int SourceId { get; set; }
}


}
