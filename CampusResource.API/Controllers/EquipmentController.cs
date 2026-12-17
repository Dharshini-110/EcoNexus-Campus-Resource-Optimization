using CampusResource.API.Data;
using CampusResource.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace CampusResource.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class EquipmentController : ControllerBase
    {
        private readonly CampusDbContext _context;

        public EquipmentController(CampusDbContext context)
        {
            _context = context;
        }

        // GET: api/equipment
        [HttpGet]
        public async Task<IActionResult> GetEquipment()
        {
            var equipment = await _context.Equipment
                .AsNoTracking()
                .OrderBy(e => e.EquipmentName)
                .Select(e => new
                {
                    e.EquipmentId,
                    e.EquipmentName,
                    e.EquipmentType,
                    e.Quantity,
                    e.PowerRatingWatts,
                    e.IsOperational,
                    e.IsSwitchedOn,
                    e.RoomId,
                    RoomName = e.Room!.RoomName,
                    HasActiveMaintenanceReport = _context.MaintenanceReports
                        .Any(report =>
                            report.EquipmentId == e.EquipmentId &&
                            report.Status != "Completed")
                })
                .ToListAsync();

            return Ok(equipment);
        }

        // GET: api/equipment/1
        [HttpGet("{id}")]
        public async Task<IActionResult> GetEquipmentById(int id)
        {
            var equipment = await _context.Equipment
                .AsNoTracking()
                .Where(e => e.EquipmentId == id)
                .Select(e => new
                {
                    e.EquipmentId,
                    e.EquipmentName,
                    e.EquipmentType,
                    e.Quantity,
                    e.PowerRatingWatts,
                    e.IsOperational,
                    e.IsSwitchedOn,
                    e.RoomId,
                    RoomName = e.Room!.RoomName,
                    HasActiveMaintenanceReport = _context.MaintenanceReports
                        .Any(report =>
                            report.EquipmentId == e.EquipmentId &&
                            report.Status != "Completed")
                })
                .FirstOrDefaultAsync();

            if (equipment == null)
                return NotFound(new { message = "Equipment not found." });

            return Ok(equipment);
        }

        // POST: api/equipment
        [Authorize(Roles = "Administrator")]
        [HttpPost]
        public async Task<IActionResult> AddEquipment(EquipmentRequest request)
        {
            var roomExists = await _context.Rooms
                .AnyAsync(r => r.RoomId == request.RoomId);

            if (!roomExists)
                return BadRequest(new { message = "Invalid Room ID." });

            if (!request.IsOperational && request.IsSwitchedOn)
                return BadRequest(new
                {
                    message = "Unavailable equipment cannot be switched on."
                });

            var equipment = new Equipment
            {
                EquipmentName = request.EquipmentName.Trim(),
                EquipmentType = request.EquipmentType.Trim(),
                Quantity = request.Quantity,
                PowerRatingWatts = request.PowerRatingWatts,
                IsOperational = request.IsOperational,
                IsSwitchedOn = request.IsSwitchedOn,
                RoomId = request.RoomId
            };

            _context.Equipment.Add(equipment);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetEquipmentById),
                new { id = equipment.EquipmentId },
                new
                {
                    message = "Equipment added successfully.",
                    equipment.EquipmentId,
                    equipment.EquipmentName,
                    equipment.EquipmentType,
                    equipment.Quantity,
                    equipment.PowerRatingWatts,
                    equipment.IsOperational,
                    equipment.IsSwitchedOn,
                    equipment.RoomId
                });
        }

        // PUT: api/equipment/1
        [Authorize(Roles = "Administrator")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateEquipment(
            int id, EquipmentRequest request)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            var equipment = await _context.Equipment
                .FindAsync(id);

            if (equipment == null)
                return NotFound(new { message = "Equipment not found." });

            if (await _context.MaintenanceReports.AnyAsync(report =>
                    report.EquipmentId == id &&
                    report.Status != "Completed"))
            {
                return Conflict(new
                {
                    message = "Equipment under active maintenance cannot be edited or reassigned."
                });
            }

            var roomExists = await _context.Rooms
                .AnyAsync(r => r.RoomId == request.RoomId);

            if (!roomExists)
                return BadRequest(new { message = "Invalid Room ID." });

            if (!request.IsOperational && request.IsSwitchedOn)
                return BadRequest(new
                {
                    message = "Unavailable equipment cannot be switched on."
                });

            equipment.EquipmentName = request.EquipmentName.Trim();
            equipment.EquipmentType = request.EquipmentType.Trim();
            equipment.Quantity = request.Quantity;
            equipment.PowerRatingWatts = request.PowerRatingWatts;
            equipment.IsOperational = request.IsOperational;
            equipment.IsSwitchedOn = request.IsSwitchedOn;
            equipment.RoomId = request.RoomId;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new
            {
                message = "Equipment updated successfully.",
                equipment.EquipmentId,
                equipment.EquipmentName,
                equipment.EquipmentType,
                equipment.Quantity,
                equipment.PowerRatingWatts,
                equipment.IsOperational,
                equipment.IsSwitchedOn,
                equipment.RoomId
            });
        }

        // DELETE: api/equipment/1
        [Authorize(Roles = "Administrator")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteEquipment(int id)
        {
            var equipment = await _context.Equipment
                .FindAsync(id);

            if (equipment == null)
                return NotFound(new { message = "Equipment not found." });

            _context.Equipment.Remove(equipment);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Equipment deleted successfully."
            });
        }

        // PUT: api/equipment/1/toggle
        [Authorize(Roles = "Administrator,Facility Manager")]
        [HttpPut("{id}/toggle")]
        public async Task<IActionResult> ToggleEquipment(int id)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            var equipment = await _context.Equipment
                .FirstOrDefaultAsync(e => e.EquipmentId == id);

            if (equipment == null)
                return NotFound(new { message = "Equipment not found." });

            if (!equipment.IsOperational)
                return BadRequest(new
                {
                    message = "This equipment is not operational."
                });

            if (await _context.MaintenanceReports.AnyAsync(report =>
                report.EquipmentId == id &&
                report.Status != "Completed"))
            {
                return Conflict(new
                {
                    message = "Equipment under maintenance cannot be switched on or off."
                });
            }

            equipment.IsSwitchedOn = !equipment.IsSwitchedOn;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new
            {
                equipment.EquipmentId,
                equipment.EquipmentName,
                equipment.IsSwitchedOn,
                message = "Equipment state updated in the database."
            });
        }
    }

    public class EquipmentRequest
    {
        [Required]
        [MaxLength(100)]
        public string EquipmentName { get; set; } = string.Empty;

        [Required]
        [RegularExpression(
            "^(Lighting|Fans|Air Conditioning|Computers|Projectors|Laboratory Equipment|Audio Visual|Network Equipment|Security Equipment|Pumps|Other)$",
            ErrorMessage = "Select a supported equipment category.")]
        public string EquipmentType { get; set; } = string.Empty;

        [Range(1, 1000)]
        public int Quantity { get; set; }

        [Range(0.1, 100000)]
        public double PowerRatingWatts { get; set; }

        public bool IsOperational { get; set; } = true;

        public bool IsSwitchedOn { get; set; }

        [Range(1, int.MaxValue)]
        public int RoomId { get; set; }
    }
}
