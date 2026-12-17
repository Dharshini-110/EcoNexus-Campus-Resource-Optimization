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
public class EnergyRecordsController : ControllerBase
{
private readonly CampusDbContext _context;
private readonly decimal _electricityRatePerKWh;

    public EnergyRecordsController(
        CampusDbContext context,
        IConfiguration configuration)
    {
        _context = context;
        _electricityRatePerKWh = configuration.GetValue<decimal>(
            "EnergyOptimization:ElectricityRatePerKWh",
            7.5m);
    }

    // GET: api/energyrecords
    [HttpGet]
    public async Task<IActionResult> GetEnergyRecords()
    {
        var records = await _context.EnergyRecords
            .AsNoTracking()
            .OrderByDescending(e => e.RecordedAt)
            .Select(e => new
            {
                e.EnergyRecordId,
                e.EnergyConsumedKWh,
                e.Cost,
                e.RecordedAt,
                e.DataSource,
                e.RoomId,
                RoomName = e.Room!.RoomName
            })
            .ToListAsync();

        return Ok(records);
    }

    // GET: api/energyrecords/1
    [HttpGet("{id}")]
    public async Task<IActionResult> GetEnergyRecordById(int id)
    {
        var record = await _context.EnergyRecords
            .AsNoTracking()
            .Where(e => e.EnergyRecordId == id)
            .Select(e => new
            {
                e.EnergyRecordId,
                e.EnergyConsumedKWh,
                e.Cost,
                e.RecordedAt,
                e.DataSource,
                e.RoomId,
                RoomName = e.Room!.RoomName
            })
            .FirstOrDefaultAsync();

        if (record == null)
            return NotFound(new { message = "Energy record not found." });

        return Ok(record);
    }

    // POST: api/energyrecords
    [Authorize(Roles = "Administrator,Facility Manager")]
    [HttpPost]
    public async Task<IActionResult> AddEnergyRecord(
        EnergyRecordRequest request)
    {
        var roomExists = await _context.Rooms
            .AnyAsync(r => r.RoomId == request.RoomId);

        if (!roomExists)
            return BadRequest(new { message = "Invalid Room ID." });

        var record = new EnergyRecord
        {
            EnergyConsumedKWh = request.EnergyConsumedKWh,
            Cost = CalculateCost(request.EnergyConsumedKWh),
            RecordedAt = request.RecordedAt ?? DateTime.UtcNow,
            DataSource = request.DataSource,
            RoomId = request.RoomId
        };

        _context.EnergyRecords.Add(record);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetEnergyRecordById),
            new { id = record.EnergyRecordId },
            new
            {
                message = "Energy record added successfully.",
                record.EnergyRecordId,
                record.EnergyConsumedKWh,
                record.Cost,
                record.RecordedAt,
                record.DataSource,
                record.RoomId
            });
    }

    // PUT: api/energyrecords/1
    [Authorize(Roles = "Administrator,Facility Manager")]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateEnergyRecord(
        int id, EnergyRecordRequest request)
    {
        var record = await _context.EnergyRecords.FindAsync(id);

        if (record == null)
            return NotFound(new { message = "Energy record not found." });

        var roomExists = await _context.Rooms
            .AnyAsync(r => r.RoomId == request.RoomId);

        if (!roomExists)
            return BadRequest(new { message = "Invalid Room ID." });

        record.EnergyConsumedKWh = request.EnergyConsumedKWh;
        record.Cost = CalculateCost(request.EnergyConsumedKWh);
        record.RecordedAt = request.RecordedAt ?? record.RecordedAt;
        record.DataSource = request.DataSource;
        record.RoomId = request.RoomId;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Energy record updated successfully.",
            record.EnergyRecordId,
            record.EnergyConsumedKWh,
            record.Cost,
            record.RecordedAt,
            record.DataSource,
            record.RoomId
        });
    }

    // DELETE: api/energyrecords/1
    [Authorize(Roles = "Administrator")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteEnergyRecord(int id)
    {
        var record = await _context.EnergyRecords.FindAsync(id);

        if (record == null)
            return NotFound(new { message = "Energy record not found." });

        _context.EnergyRecords.Remove(record);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Energy record deleted successfully."
        });
    }

    private decimal CalculateCost(double energyConsumedKWh)
    {
        return Math.Round(
            (decimal)energyConsumedKWh * _electricityRatePerKWh,
            2,
            MidpointRounding.AwayFromZero);
    }
}

public class EnergyRecordRequest
{
    [Range(0.01, 1000000)]
    public double EnergyConsumedKWh { get; set; }

    [Range(typeof(decimal), "0.01", "100000000")]
    public decimal Cost { get; set; }

    public DateTime? RecordedAt { get; set; }

    [Required]
    public string DataSource { get; set; } = "Manual";

    [Range(1, int.MaxValue)]
    public int RoomId { get; set; }
}

}

