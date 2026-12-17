using CampusResource.API.Data;
using CampusResource.API.DTOs;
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
    public class RoomsController : ControllerBase
    {
        private readonly CampusDbContext _context;

        public RoomsController(CampusDbContext context)
        {
            _context = context;
        }

        // 1. GET: api/rooms
        // Retrieve all rooms with building and department details.

        [HttpGet]
        public async Task<IActionResult> GetRooms()
        {
            var rooms = await _context.Rooms
                .AsNoTracking()
                .OrderBy(r => r.RoomName)
                .Select(r => new
                {
                    r.RoomId,
                    r.RoomName,
                    r.RoomType,
                    r.Capacity,
                    r.CurrentOccupancy,
                    r.UnrecordedOccupancy,
                    RecordedOccupantCount = r.Occupants.Count(
                        occupant => occupant.IsPresent),
                    r.IsOccupied,
                    r.BuildingId,
                    BuildingName = r.Building!.BuildingName,
                    r.DepartmentId,
                    DepartmentName = r.Department!.DepartmentName
                })
                .ToListAsync();

            return Ok(rooms);
        }


        // 2. GET: api/rooms/1
        // Retrieve a particular room using its ID.

        [HttpGet("{id}")]
        public async Task<IActionResult> GetRoomById(int id)
        {
            var room = await _context.Rooms
                .AsNoTracking()
                .Where(r => r.RoomId == id)
                .Select(r => new
                {
                    r.RoomId,
                    r.RoomName,
                    r.RoomType,
                    r.Capacity,
                    r.CurrentOccupancy,
                    r.UnrecordedOccupancy,
                    RecordedOccupantCount = r.Occupants.Count(
                        occupant => occupant.IsPresent),
                    r.IsOccupied,
                    r.BuildingId,
                    BuildingName = r.Building!.BuildingName,
                    r.DepartmentId,
                    DepartmentName = r.Department!.DepartmentName
                })
                .FirstOrDefaultAsync();

            if (room == null)
            {
                return NotFound(new
                {
                    message = "Room not found."
                });
            }

            return Ok(room);
        }

        [HttpGet("{id}/reallocation-options")]
        public async Task<IActionResult> GetReallocationOptions(int id)
        {
            var sourceRoom = await _context.Rooms
                .AsNoTracking()
                .Where(room => room.RoomId == id)
                .Select(room => new
                {
                    room.RoomId,
                    room.CurrentOccupancy,
                    room.RoomType,
                    room.DepartmentId
                })
                .FirstOrDefaultAsync();

            if (sourceRoom == null)
                return NotFound(new { message = "Room not found." });

            if (sourceRoom.CurrentOccupancy <= 0)
                return Ok(Array.Empty<object>());

            var options = await _context.Rooms
                .AsNoTracking()
                .Where(room =>
                    room.RoomId != id &&
                    room.DepartmentId == sourceRoom.DepartmentId &&
                    room.Capacity - room.CurrentOccupancy >= sourceRoom.CurrentOccupancy)
                .OrderBy(room => room.CurrentOccupancy == 0 ? 0 : 1)
                .ThenBy(room => room.RoomType == sourceRoom.RoomType ? 0 : 1)
                .ThenBy(room => room.Capacity - room.CurrentOccupancy)
                .Select(room => new
                {
                    room.RoomId,
                    room.RoomName,
                    room.RoomType,
                    room.Capacity,
                    room.CurrentOccupancy,
                    AvailableSeats = room.Capacity - room.CurrentOccupancy,
                    room.BuildingId,
                    BuildingName = room.Building!.BuildingName,
                    room.DepartmentId
                })
                .ToListAsync();

            return Ok(options);
        }

        // 3. POST: api/rooms
        // Add a new room.

        [Authorize(Roles = "Administrator")]
        [HttpPost]
        public async Task<IActionResult> AddRoom(RoomRequest request)
        {
            var buildingExists = await _context.Buildings
                .AnyAsync(b => b.BuildingId == request.BuildingId);

            if (!buildingExists)
            {
                return BadRequest(new
                {
                    message = "Invalid Building ID."
                });
            }

            if (!await _context.Departments
                .AnyAsync(department =>
                    department.DepartmentId == request.DepartmentId))
            {
                return BadRequest(new
                {
                    message = "The selected department does not exist."
                });
            }

            int currentOccupancy = request.CurrentOccupancy
                ?? (request.IsOccupied ? 1 : 0);

            if (currentOccupancy > request.Capacity)
                return BadRequest(new
                {
                    message = "Current occupancy cannot exceed room capacity."
                });

            var room = new Room
            {
                RoomName = request.RoomName,
                RoomType = request.RoomType,
                Capacity = request.Capacity,
                CurrentOccupancy = currentOccupancy,
                UnrecordedOccupancy = currentOccupancy,
                IsOccupied = currentOccupancy > 0,
                BuildingId = request.BuildingId,
                DepartmentId = request.DepartmentId
            };

            _context.Rooms.Add(room);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetRoomById),
                new { id = room.RoomId },
                new
                {
                    message = "Room added successfully.",
                    room.RoomId,
                    room.RoomName,
                    room.RoomType,
                    room.Capacity,
                    room.CurrentOccupancy,
                    room.UnrecordedOccupancy,
                    room.IsOccupied,
                    room.BuildingId,
                    room.DepartmentId
                }
            );
        }


        // 4. PUT: api/rooms/1
        // Update an existing room.

        [Authorize(Roles = "Administrator")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateRoom(
            int id,
            RoomRequest request)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            var room = await _context.Rooms.FindAsync(id);

            if (room == null)
            {
                return NotFound(new
                {
                    message = "Room not found."
                });
            }

            var buildingExists = await _context.Buildings
                .AnyAsync(b => b.BuildingId == request.BuildingId);

            if (!buildingExists)
            {
                return BadRequest(new
                {
                    message = "Invalid Building ID."
                });
            }

            if (!await _context.Departments
                .AnyAsync(department =>
                    department.DepartmentId == request.DepartmentId))
            {
                return BadRequest(new
                {
                    message = "The selected department does not exist."
                });
            }

            int currentOccupancy = request.CurrentOccupancy
                ?? (request.IsOccupied ? Math.Min(1, request.Capacity) : 0);

            if (currentOccupancy > request.Capacity)
                return BadRequest(new
                {
                    message = "Current occupancy cannot exceed room capacity."
                });

            int recordedOccupants = await _context.RoomOccupants.CountAsync(
                occupant => occupant.RoomId == id && occupant.IsPresent);
            if (currentOccupancy < recordedOccupants)
                return Conflict(new
                {
                    message = "Current occupancy cannot be lower than the number of recorded occupants. Mark occupants as departed first."
                });

            room.RoomName = request.RoomName;
            room.RoomType = request.RoomType;
            room.Capacity = request.Capacity;
            room.CurrentOccupancy = currentOccupancy;
            room.UnrecordedOccupancy = currentOccupancy - recordedOccupants;
            room.IsOccupied = currentOccupancy > 0;
            room.BuildingId = request.BuildingId;
            room.DepartmentId = request.DepartmentId;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new
            {
                message = "Room updated successfully.",
                room.RoomId,
                room.RoomName,
                room.RoomType,
                room.Capacity,
                room.CurrentOccupancy,
                room.UnrecordedOccupancy,
                room.IsOccupied,
                room.BuildingId,
                room.DepartmentId
            });
        }


        // 5. DELETE: api/rooms/1
        // Delete an existing room.

        [Authorize(Roles = "Administrator")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRoom(int id)
        {
            var room = await _context.Rooms.FindAsync(id);

            if (room == null)
            {
                return NotFound(new
                {
                    message = "Room not found."
                });
            }

            if (room.CurrentOccupancy > 0)
                return Conflict(new
                {
                    message = "Cannot delete an occupied room. Update its occupancy or approve a reallocation first."
                });

            if (await _context.RoomOccupants.AnyAsync(
                occupant => occupant.RoomId == id))
                return Conflict(new
                {
                    message = "Cannot delete a room with occupant history."
                });

            _context.Rooms.Remove(room);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Room deleted successfully."
            });
        }

        [Authorize(Roles = "Administrator,Facility Manager")]
        [HttpPut("{id}/occupancy")]
        public async Task<IActionResult> UpdateOccupancy(
            int id,
            RoomOccupancyRequest request)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            var room = await _context.Rooms.FindAsync(id);

            if (room == null)
                return NotFound(new { message = "Room not found." });

            if (request.CurrentOccupancy > room.Capacity)
                return BadRequest(new
                {
                    message = "Current occupancy cannot exceed room capacity."
                });

            int recordedOccupants = await _context.RoomOccupants.CountAsync(
                occupant => occupant.RoomId == id && occupant.IsPresent);
            if (request.CurrentOccupancy < recordedOccupants)
                return Conflict(new
                {
                    message = "Current occupancy cannot be lower than the number of recorded occupants. Mark occupants as departed first."
                });

            room.CurrentOccupancy = request.CurrentOccupancy;
            room.UnrecordedOccupancy =
                request.CurrentOccupancy - recordedOccupants;
            room.IsOccupied = request.CurrentOccupancy > 0;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new
            {
                room.RoomId,
                room.CurrentOccupancy,
                room.UnrecordedOccupancy,
                room.Capacity,
                room.IsOccupied
            });
        }

        [Authorize(Roles = "Administrator,Facility Manager")]
        [HttpGet("{id}/occupants")]
        public async Task<IActionResult> GetRoomOccupants(int id)
        {
            var room = await _context.Rooms
                .AsNoTracking()
                .Where(item => item.RoomId == id)
                .Select(item => new
                {
                    item.RoomId,
                    item.Capacity,
                    item.CurrentOccupancy,
                    item.UnrecordedOccupancy
                })
                .FirstOrDefaultAsync();

            if (room == null)
                return NotFound(new { message = "Room not found." });

            var occupants = await _context.RoomOccupants
                .AsNoTracking()
                .Where(occupant => occupant.RoomId == id && occupant.IsPresent)
                .OrderBy(occupant => occupant.FullName)
                .Select(occupant => new
                {
                    occupant.RoomOccupantId,
                    occupant.FullName,
                    occupant.CampusId,
                    occupant.Department,
                    occupant.RoomId,
                    occupant.CreatedAt
                })
                .ToListAsync();

            return Ok(new
            {
                room.RoomId,
                room.Capacity,
                room.CurrentOccupancy,
                room.UnrecordedOccupancy,
                RecordedOccupantCount = occupants.Count,
                Occupants = occupants
            });
        }

        [Authorize(Roles = "Administrator,Facility Manager")]
        [HttpPost("{id}/occupants")]
        public async Task<IActionResult> AddRoomOccupant(
            int id,
            RoomOccupantDto request)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
                return NotFound(new { message = "Room not found." });

            string campusId = request.CampusId.Trim();
            var occupant = await _context.RoomOccupants
                .FirstOrDefaultAsync(item => item.CampusId == campusId);

            if (occupant?.IsPresent == true)
                return Conflict(new
                {
                    message = "This campus ID is already recorded as present in a room."
                });

            bool documentingExistingOccupancy =
                room.UnrecordedOccupancy > 0;
            if (!documentingExistingOccupancy &&
                room.CurrentOccupancy >= room.Capacity)
                return Conflict(new
                {
                    message = "This room has no remaining capacity."
                });

            if (occupant == null)
            {
                occupant = new RoomOccupant
                {
                    FullName = request.FullName.Trim(),
                    CampusId = campusId,
                    Department = request.Department.Trim(),
                    RoomId = id
                };
                _context.RoomOccupants.Add(occupant);
            }
            else
            {
                occupant.FullName = request.FullName.Trim();
                occupant.Department = request.Department.Trim();
                occupant.RoomId = id;
                occupant.IsPresent = true;
                occupant.LeftAt = null;
                occupant.UpdatedAt = DateTime.UtcNow;
            }

            if (documentingExistingOccupancy)
                room.UnrecordedOccupancy--;
            else
                room.CurrentOccupancy++;

            room.IsOccupied = room.CurrentOccupancy > 0;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new
            {
                message = "Occupant details saved.",
                occupant.RoomOccupantId,
                occupant.FullName,
                occupant.CampusId,
                occupant.Department,
                occupant.RoomId,
                room.CurrentOccupancy,
                room.UnrecordedOccupancy
            });
        }

        [Authorize(Roles = "Administrator,Facility Manager")]
        [HttpDelete("{id}/occupants/{occupantId}")]
        public async Task<IActionResult> MarkRoomOccupantDeparted(
            int id,
            int occupantId)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
                return NotFound(new { message = "Room not found." });

            var occupant = await _context.RoomOccupants
                .FirstOrDefaultAsync(item =>
                    item.RoomOccupantId == occupantId &&
                    item.RoomId == id &&
                    item.IsPresent);
            if (occupant == null)
                return NotFound(new
                {
                    message = "Present occupant not found in this room."
                });

            if (room.CurrentOccupancy <= 0)
                return Conflict(new
                {
                    message = "Room occupancy is inconsistent; refresh before updating."
                });

            occupant.IsPresent = false;
            occupant.LeftAt = DateTime.UtcNow;
            occupant.UpdatedAt = DateTime.UtcNow;
            room.CurrentOccupancy--;
            room.IsOccupied = room.CurrentOccupancy > 0;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new
            {
                message = "Occupant marked as departed.",
                room.RoomId,
                room.CurrentOccupancy,
                room.UnrecordedOccupancy
            });
        }
    }


    // Request model for adding and updating rooms.

    public class RoomRequest
    {
        [Required]
        public string RoomName { get; set; } = string.Empty;

        [Required]
        public string RoomType { get; set; } = string.Empty;

        [Range(1, 1000)]
        public int Capacity { get; set; }

        [Range(0, 1000)]
        public int? CurrentOccupancy { get; set; }

        public bool IsOccupied { get; set; }

        [Range(1, int.MaxValue)]
        public int BuildingId { get; set; }

        [Range(1, int.MaxValue)]
        public int DepartmentId { get; set; }
    }

    public class RoomOccupancyRequest
    {
        [Range(0, 1000)]
        public int CurrentOccupancy { get; set; }
    }
}
