using System.Net;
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
    [Authorize(Roles = "Administrator,Facility Manager")]
    [Route("api/maintenance")]
    public class MaintenanceController : ControllerBase
    {
        private readonly CampusDbContext _context;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<MaintenanceController> _logger;

        public MaintenanceController(
            CampusDbContext context,
            IEmailSender emailSender,
            ILogger<MaintenanceController> logger)
        {
            _context = context;
            _emailSender = emailSender;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetReports()
        {
            var query = _context.MaintenanceReports
                .AsNoTracking()
                .AsQueryable();

            if (!User.IsInRole("Administrator"))
            {
                int userId = GetCurrentUserId();
                query = query.Where(report => report.ReportedByUserId == userId);
            }

            var reports = await query
                .OrderByDescending(report => report.UpdatedAt)
                .Select(report => new
                {
                    report.MaintenanceReportId,
                    report.Description,
                    report.ExpectedRepairDurationHours,
                    report.ExpectedCompletionDate,
                    report.Status,
                    report.CreatedAt,
                    report.UpdatedAt,
                    report.CompletedAt,
                    report.EquipmentId,
                    EquipmentName = report.Equipment!.EquipmentName,
                    report.Equipment!.RoomId,
                    RoomName = report.Equipment.Room!.RoomName,
                    report.ReportedByUserId,
                    ReportedByName = report.ReportedByUser!.FullName,
                    report.ApprovedByUserId
                })
                .ToListAsync();

            return Ok(reports.Select(report => new
            {
                report.MaintenanceReportId,
                report.Description,
                report.ExpectedRepairDurationHours,
                ExpectedCompletionDate = DateOnly.FromDateTime(
                    report.ExpectedCompletionDate),
                report.Status,
                CreatedAt = AsUtc(report.CreatedAt),
                UpdatedAt = AsUtc(report.UpdatedAt),
                CompletedAt = AsUtc(report.CompletedAt),
                report.EquipmentId,
                report.EquipmentName,
                report.RoomId,
                report.RoomName,
                report.ReportedByUserId,
                report.ReportedByName,
                report.ApprovedByUserId
            }));
        }

        [Authorize(Roles = "Facility Manager")]
        [HttpPost]
        public async Task<IActionResult> CreateReport(
            CreateMaintenanceReportDto dto)
        {
            DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5.5));
            if (dto.ExpectedCompletionDate == default ||
                dto.ExpectedCompletionDate < today)
            {
                ModelState.AddModelError(
                    nameof(dto.ExpectedCompletionDate),
                    "Expected completion date must be today or a future date.");
                return ValidationProblem(ModelState);
            }

            int reporterId = GetCurrentUserId();
            await using var transaction = await _context.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            var equipment = await _context.Equipment
                .FirstOrDefaultAsync(item => item.EquipmentId == dto.EquipmentId);

            if (equipment == null)
                return NotFound(new { message = "Equipment not found." });

            bool openReportExists = await _context.MaintenanceReports
                .AnyAsync(report =>
                    report.EquipmentId == equipment.EquipmentId &&
                    report.Status != "Completed");
            if (openReportExists)
                return Conflict(new
                {
                    message = "This equipment already has an open maintenance report."
                });

            var report = new MaintenanceReport
            {
                Description = dto.Description.Trim(),
                ExpectedRepairDurationHours = dto.ExpectedRepairDurationHours,
                ExpectedCompletionDate = dto.ExpectedCompletionDate.ToDateTime(
                    TimeOnly.MinValue,
                    DateTimeKind.Utc),
                EquipmentId = equipment.EquipmentId,
                ReportedByUserId = reporterId
            };

            equipment.IsOperational = false;
            equipment.IsSwitchedOn = false;
            _context.MaintenanceReports.Add(report);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var reporter = await _context.AppUsers
                .AsNoTracking()
                .Where(user => user.AppUserId == reporterId)
                .Select(user => new { user.Email, user.FullName })
                .SingleAsync();
            var administrators = await GetActiveAdministratorEmails();

            try
            {
                await NotifyRepairUpdate(
                    report,
                    equipment.EquipmentName,
                    reporter.Email,
                    reporter.FullName,
                    administrators,
                    "Reported");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Maintenance report notification failed for report {ReportId}.",
                    report.MaintenanceReportId);
                return StatusCode(503, new
                {
                    report.MaintenanceReportId,
                    message = "The repair was reported, but its notification email could not be sent."
                });
            }

            return Created(
                "/api/maintenance",
                new
                {
                    report.MaintenanceReportId,
                    report.Status,
                    report.EquipmentId,
                    report.ReportedByUserId
                });
        }

        [HttpPut("{id:int}/status")]
        public async Task<IActionResult> UpdateStatus(
            int id,
            UpdateMaintenanceStatusDto dto)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            var report = await _context.MaintenanceReports
                .Include(item => item.Equipment)
                .Include(item => item.ReportedByUser)
                .FirstOrDefaultAsync(item => item.MaintenanceReportId == id);

            if (report == null)
                return NotFound(new { message = "Maintenance report not found." });

            bool isAdministrator = User.IsInRole("Administrator");
            int userId = GetCurrentUserId();

            if (!isAdministrator && report.ReportedByUserId != userId)
                return Forbid();

            bool validTransition = (report.Status, dto.Status) switch
            {
                ("Reported", "Approved") => isAdministrator,
                ("Approved", "In Progress") => true,
                ("In Progress", "Completed") => true,
                _ => false
            };

            if (!validTransition)
                return Conflict(new
                {
                    message = "This status transition is not allowed."
                });

            if (dto.Status == "Approved")
                report.ApprovedByUserId = userId;

            if (dto.Status == "Completed")
            {
                report.CompletedAt = DateTime.UtcNow;
                report.Equipment!.IsOperational = true;
                report.Equipment.IsSwitchedOn = false;
            }

            report.Status = dto.Status;
            report.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var administrators = await GetActiveAdministratorEmails();
            try
            {
                await NotifyRepairUpdate(
                    report,
                    report.Equipment!.EquipmentName,
                    report.ReportedByUser!.Email,
                    report.ReportedByUser.FullName,
                    administrators,
                    report.Status);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Maintenance status notification failed for report {ReportId}.",
                    report.MaintenanceReportId);
                return StatusCode(503, new
                {
                    message = "The repair status was updated, but its notification email could not be sent."
                });
            }

            return Ok(new
            {
                report.MaintenanceReportId,
                report.Status,
                UpdatedAt = AsUtc(report.UpdatedAt),
                CompletedAt = AsUtc(report.CompletedAt)
            });
        }

        // MySQL DATETIME preserves the UTC clock value but not DateTime.Kind.
        private static DateTime AsUtc(DateTime value) =>
            DateTime.SpecifyKind(value, DateTimeKind.Utc);

        private static DateTime? AsUtc(DateTime? value) =>
            value.HasValue ? AsUtc(value.Value) : null;

        private int GetCurrentUserId()
        {
            string? value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out int userId) ? userId : 0;
        }

        private Task<List<string>> GetActiveAdministratorEmails()
        {
            return _context.AppUsers
                .AsNoTracking()
                .Where(user => user.Role == "Administrator" && user.IsActive)
                .Select(user => user.Email)
                .ToListAsync();
        }

        private async Task NotifyRepairUpdate(
            MaintenanceReport report,
            string equipmentName,
            string reporterEmail,
            string reporterName,
            IEnumerable<string> administratorEmails,
            string status)
        {
            string safeName = WebUtility.HtmlEncode(reporterName);
            string safeEquipmentName = WebUtility.HtmlEncode(equipmentName);
            string safeDescription = WebUtility.HtmlEncode(report.Description);
            string subject = $"EcoNexus maintenance {status}: {equipmentName}";
            string message =
                $"<p>Hello {safeName},</p>" +
                $"<p>Maintenance report #{report.MaintenanceReportId} for " +
                $"<strong>{safeEquipmentName}</strong> is now <strong>{status}</strong>.</p>" +
                $"<p>{safeDescription}</p>";

            var recipients = administratorEmails
                .Append(reporterEmail)
                .Distinct(StringComparer.OrdinalIgnoreCase);

            foreach (string recipient in recipients)
                await _emailSender.SendEmailAsync(recipient, subject, message);
        }
    }
}
