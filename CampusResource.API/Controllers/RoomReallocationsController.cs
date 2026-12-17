using System.Security.Claims;
using CampusResource.API.Data;
using CampusResource.API.DTOs;
using CampusResource.API.Models;
using CampusResource.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusResource.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/roomreallocations")]
    public class RoomReallocationsController : ControllerBase
    {
        private readonly CampusDbContext _context;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<RoomReallocationsController> _logger;

        public RoomReallocationsController(
            CampusDbContext context,
            IEmailSender emailSender,
            ILogger<RoomReallocationsController> logger)
        {
            _context = context;
            _emailSender = emailSender;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetRequests()
        {
            bool isAdministrator = User.IsInRole("Administrator");
            int userId = GetCurrentUserId();
            var requests = await _context.RoomReallocationRequests
                .AsNoTracking()
                .Where(request =>
                    isAdministrator || request.RequestedByUserId == userId)
                .OrderByDescending(request => request.RequestedAt)
                .Select(request => new
                {
                    request.RoomReallocationRequestId,
                    request.SourceRoomId,
                    SourceRoomName = request.SourceRoom!.RoomName,
                    request.TargetRoomId,
                    TargetRoomName = request.TargetRoom!.RoomName,
                    request.RequestedOccupants,
                    request.Reason,
                    request.Status,
                    request.RequestedAt,
                    request.ReviewedAt,
                    request.ReviewNote,
                    RequesterName = request.RequestedByUser!.FullName
                })
                .ToListAsync();

            return Ok(requests);
        }

        [HttpPost]
        public async Task<IActionResult> CreateRequest(
            CreateRoomReallocationDto dto)
        {
            if (dto.SourceRoomId == dto.TargetRoomId)
                return BadRequest(new
                {
                    message = "Choose a different destination room."
                });

            var sourceRoom = await _context.Rooms.FindAsync(dto.SourceRoomId);
            var targetRoom = await _context.Rooms.FindAsync(dto.TargetRoomId);

            if (sourceRoom == null || targetRoom == null)
                return BadRequest(new { message = "The selected room does not exist." });

            if (sourceRoom.DepartmentId != targetRoom.DepartmentId)
            {
                return BadRequest(new
                {
                    message = "Source and destination rooms must belong to the same department."
                });
            }

            if (sourceRoom.CurrentOccupancy <= 0)
                return Conflict(new
                {
                    message = "Only rooms with occupants can be reallocated."
                });

            int recordedOccupants = await _context.RoomOccupants.CountAsync(
                occupant => occupant.RoomId == sourceRoom.RoomId && occupant.IsPresent);
            if (sourceRoom.UnrecordedOccupancy + recordedOccupants !=
                sourceRoom.CurrentOccupancy)
                return Conflict(new
                {
                    message = "Recorded occupant details do not match the source occupancy."
                });

            if (targetRoom.Capacity - targetRoom.CurrentOccupancy <
                sourceRoom.CurrentOccupancy)
            {
                return Conflict(new
                {
                    message = "The destination room no longer has enough available capacity."
                });
            }

            bool pendingRequestExists = await _context.RoomReallocationRequests
                .AnyAsync(request =>
                    request.SourceRoomId == dto.SourceRoomId &&
                    request.Status == "Pending");

            if (pendingRequestExists)
                return Conflict(new
                {
                    message = "A reallocation request for this room is already pending."
                });

            var request = new RoomReallocationRequest
            {
                SourceRoomId = sourceRoom.RoomId,
                TargetRoomId = targetRoom.RoomId,
                RequestedByUserId = GetCurrentUserId(),
                RequestedOccupants = sourceRoom.CurrentOccupancy,
                Reason = dto.Reason.Trim(),
                Status = "Pending"
            };

            _context.RoomReallocationRequests.Add(request);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetRequests),
                null,
                new
                {
                    request.RoomReallocationRequestId,
                    request.SourceRoomId,
                    request.TargetRoomId,
                    request.RequestedOccupants,
                    request.Status,
                    request.RequestedAt
                });
        }

        [Authorize(Roles = "Administrator")]
        [HttpPost("{id}/review")]
        public async Task<IActionResult> ReviewRequest(
            int id,
            ReviewRoomReallocationDto dto)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var request = await _context.RoomReallocationRequests
                .FirstOrDefaultAsync(item =>
                    item.RoomReallocationRequestId == id);

            if (request == null)
                return NotFound(new { message = "Reallocation request not found." });

            if (request.Status != "Pending")
                return Conflict(new { message = "This request has already been reviewed." });

            if (dto.Approve)
            {
                var sourceRoom = await _context.Rooms.FindAsync(request.SourceRoomId);
                var targetRoom = await _context.Rooms.FindAsync(request.TargetRoomId);

                if (sourceRoom == null || targetRoom == null)
                    return Conflict(new
                    {
                        message = "The source or destination room no longer exists."
                    });

                if (sourceRoom.DepartmentId != targetRoom.DepartmentId)
                {
                    return Conflict(new
                    {
                        message = "Source and destination rooms must belong to the same department."
                    });
                }

                if (sourceRoom.CurrentOccupancy != request.RequestedOccupants)
                    return Conflict(new
                    {
                        message = "The source room occupancy changed after this request. Submit a new request with the current count."
                    });

                var sourceOccupants = await _context.RoomOccupants
                    .Where(occupant =>
                        occupant.RoomId == sourceRoom.RoomId &&
                        occupant.IsPresent)
                    .ToListAsync();

                if (sourceRoom.UnrecordedOccupancy + sourceOccupants.Count !=
                    sourceRoom.CurrentOccupancy)
                    return Conflict(new
                    {
                        message = "Recorded occupant details do not match the source occupancy. Refresh and reconcile the room first."
                    });

                if (targetRoom.Capacity - targetRoom.CurrentOccupancy <
                    request.RequestedOccupants)
                {
                    return Conflict(new
                    {
                        message = "The destination room no longer has enough available capacity."
                    });
                }

                int unrecordedOccupants = sourceRoom.UnrecordedOccupancy;
                foreach (var occupant in sourceOccupants)
                {
                    occupant.RoomId = targetRoom.RoomId;
                    occupant.UpdatedAt = DateTime.UtcNow;
                }

                sourceRoom.CurrentOccupancy = 0;
                sourceRoom.UnrecordedOccupancy = 0;
                sourceRoom.IsOccupied = false;
                targetRoom.CurrentOccupancy += request.RequestedOccupants;
                targetRoom.UnrecordedOccupancy += unrecordedOccupants;
                targetRoom.IsOccupied = targetRoom.CurrentOccupancy > 0;
                request.Status = "Approved";
            }
            else
            {
                request.Status = "Rejected";
            }

            request.ReviewNote = dto.ReviewNote?.Trim();
            request.ReviewedAt = DateTime.UtcNow;
            request.ReviewedByUserId = GetCurrentUserId();

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var requester = await _context.AppUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(user => user.AppUserId == request.RequestedByUserId);

            if (requester != null)
            {
                try
                {
                    await _emailSender.SendEmailAsync(
                        requester.Email,
                        $"EcoNexus Room Reallocation {request.Status}",
                        $"<p>Your room reallocation request was {request.Status.ToLowerInvariant()}.</p><p>{System.Net.WebUtility.HtmlEncode(request.ReviewNote ?? string.Empty)}</p>");
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Reallocation notification failed for request {RequestId}.",
                        id);
                    return StatusCode(503, new
                    {
                        message = "The reallocation review was saved, but its notification email could not be sent."
                    });
                }
            }

            return Ok(new
            {
                message = $"Reallocation request {request.Status.ToLowerInvariant()}.",
                request.Status
            });
        }

        private int GetCurrentUserId()
        {
            return int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId)
                ? userId
                : 0;
        }
    }
}
