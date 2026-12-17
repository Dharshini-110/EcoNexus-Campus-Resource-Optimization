using CampusResource.API.Data;
using CampusResource.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusResource.API.Controllers
{
[ApiController]
[Route("api/[controller]")]
public class BuildingsController : ControllerBase
{
private readonly CampusDbContext _context;

    public BuildingsController(CampusDbContext context)
    {
        _context = context;
    }

    // GET: api/buildings
    [HttpGet]
    public async Task<IActionResult> GetBuildings()
    {
        var buildings = await _context.Buildings
            .AsNoTracking()
            .Select(b => new
            {
                b.BuildingId,
                b.BuildingName,
                b.BuildingCode,
                b.DepartmentId,
                DepartmentName = b.Department != null
                    ? b.Department.DepartmentName
                    : "Unknown",
                RoomCount = b.Rooms.Count()
            })
            .OrderBy(b => b.BuildingName)
            .ToListAsync();

        return Ok(buildings);
    }

    // GET: api/buildings/1
    [HttpGet("{id}")]
    public async Task<IActionResult> GetBuilding(int id)
    {
        var building = await _context.Buildings
            .AsNoTracking()
            .Where(b => b.BuildingId == id)
            .Select(b => new
            {
                b.BuildingId,
                b.BuildingName,
                b.BuildingCode,
                b.DepartmentId,
                DepartmentName = b.Department != null
                    ? b.Department.DepartmentName
                    : "Unknown",
                RoomCount = b.Rooms.Count()
            })
            .FirstOrDefaultAsync();

        if (building == null)
            return NotFound(new { message = "Building not found." });

        return Ok(building);
    }

    // POST: api/buildings
    [HttpPost]
    public async Task<IActionResult> AddBuilding(BuildingRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.BuildingName) ||
            string.IsNullOrWhiteSpace(request.BuildingCode))
        {
            return BadRequest(new
            {
                message = "Building name and code are required."
            });
        }

        bool departmentExists = await _context.Departments
            .AnyAsync(d => d.DepartmentId == request.DepartmentId);

        if (!departmentExists)
        {
            return BadRequest(new
            {
                message = "The selected department does not exist."
            });
        }

        var building = new Building
        {
            BuildingName = request.BuildingName.Trim(),
            BuildingCode = request.BuildingCode.Trim(),
            DepartmentId = request.DepartmentId
        };

        _context.Buildings.Add(building);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetBuilding),
            new { id = building.BuildingId },
            building
        );
    }

    // PUT: api/buildings/1
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateBuilding(
        int id,
        BuildingRequest request)
    {
        var building = await _context.Buildings.FindAsync(id);

        if (building == null)
            return NotFound(new { message = "Building not found." });

        if (string.IsNullOrWhiteSpace(request.BuildingName) ||
            string.IsNullOrWhiteSpace(request.BuildingCode))
        {
            return BadRequest(new
            {
                message = "Building name and code are required."
            });
        }

        bool departmentExists = await _context.Departments
            .AnyAsync(d => d.DepartmentId == request.DepartmentId);

        if (!departmentExists)
        {
            return BadRequest(new
            {
                message = "The selected department does not exist."
            });
        }

        building.BuildingName = request.BuildingName.Trim();
        building.BuildingCode = request.BuildingCode.Trim();
        building.DepartmentId = request.DepartmentId;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Building updated successfully.",
            building
        });
    }

    // DELETE: api/buildings/1
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteBuilding(int id)
    {
        var building = await _context.Buildings
            .Include(b => b.Rooms)
            .FirstOrDefaultAsync(b => b.BuildingId == id);

        if (building == null)
            return NotFound(new { message = "Building not found." });

        if (building.Rooms.Any())
        {
            return Conflict(new
            {
                message = "Cannot delete this building because it contains rooms."
            });
        }

        _context.Buildings.Remove(building);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Building deleted successfully."
        });
    }
}

public class BuildingRequest
{
    public string BuildingName { get; set; } = string.Empty;

    public string BuildingCode { get; set; } = string.Empty;

    public int DepartmentId { get; set; }
}

}
