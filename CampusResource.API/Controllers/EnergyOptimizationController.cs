using CampusResource.API.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusResource.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/energyoptimization")]
    public class EnergyOptimizationController : ControllerBase
    {
        private readonly CampusDbContext _context;
        private readonly IConfiguration _configuration;

        public EnergyOptimizationController(
            CampusDbContext context,
            IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpGet("recommendations")]
        public async Task<IActionResult> GetRecommendations(
            [FromQuery] double savedHours = 1)
        {
            if (!double.IsFinite(savedHours) || savedHours <= 0 || savedHours > 24)
                return BadRequest(new
                {
                    message = "Saved hours must be greater than zero and at most 24."
                });

            decimal electricityRate = _configuration.GetValue<decimal>(
                "EnergyOptimization:ElectricityRatePerKWh",
                7.5m);
            decimal highUsageMultiplier = _configuration.GetValue<decimal>(
                "EnergyOptimization:HighUsageMultiplier",
                2m);
            double minimumHighUsageKWh = _configuration.GetValue<double>(
                "EnergyOptimization:MinimumHighUsageKWh",
                10d);

            var equipment = await _context.Equipment
                .AsNoTracking()
                .Where(item =>
                    item.IsOperational &&
                    item.IsSwitchedOn &&
                    item.Room != null &&
                    item.Room.CurrentOccupancy == 0)
                .Select(item => new
                {
                    item.EquipmentId,
                    item.EquipmentName,
                    item.EquipmentType,
                    item.Quantity,
                    item.PowerRatingWatts,
                    item.RoomId,
                    RoomName = item.Room!.RoomName
                })
                .ToListAsync();

            var recommendations = equipment
                .Where(item => IsEnergySavingCategory(item.EquipmentType))
                .Select(item =>
                {
                    double energySavedKWh =
                        item.PowerRatingWatts * item.Quantity / 1000d * savedHours;
                    decimal costSaved = Math.Round(
                        (decimal)energySavedKWh * electricityRate,
                        2,
                        MidpointRounding.AwayFromZero);

                    return new
                    {
                        item.EquipmentId,
                        item.EquipmentName,
                        item.EquipmentType,
                        item.RoomId,
                        item.RoomName,
                        item.Quantity,
                        item.PowerRatingWatts,
                        SavedHours = savedHours,
                        EnergySavedKWh = Math.Round(energySavedKWh, 3),
                        CostSaved = costSaved,
                        Recommendation = $"Consider switching off {item.EquipmentName} while {item.RoomName} is unoccupied."
                    };
                })
                .OrderByDescending(item => item.CostSaved)
                .ToList();

            double totalEquipmentPowerKW = equipment
                .Where(item => IsEnergySavingCategory(item.EquipmentType))
                .Sum(item => item.PowerRatingWatts * item.Quantity) / 1000d;
            double totalEnergySavedKWh = totalEquipmentPowerKW * savedHours;
            decimal totalCostSaved = Math.Round(
                (decimal)totalEnergySavedKWh * electricityRate,
                2,
                MidpointRounding.AwayFromZero);

            DateTime now = DateTime.UtcNow;
            DateTime recentStart = now.AddHours(-24);
            DateTime baselineStart = now.AddDays(-7);
            var records = await _context.EnergyRecords
                .AsNoTracking()
                .Where(record => record.RecordedAt >= baselineStart)
                .Select(record => new
                {
                    record.RoomId,
                    record.EnergyConsumedKWh,
                    record.RecordedAt,
                    RoomName = record.Room!.RoomName
                })
                .ToListAsync();

            var highConsumption = records
                .GroupBy(record => new { record.RoomId, record.RoomName })
                .Select(group =>
                {
                    double currentDayKWh = group
                        .Where(record => record.RecordedAt >= recentStart)
                        .Sum(record => record.EnergyConsumedKWh);
                    double baselineDailyAverageKWh = group
                        .Where(record => record.RecordedAt < recentStart)
                        .Sum(record => record.EnergyConsumedKWh) / 6d;

                    return new
                    {
                        group.Key.RoomId,
                        group.Key.RoomName,
                        Current24HourKWh = Math.Round(currentDayKWh, 2),
                        BaselineDailyAverageKWh = Math.Round(baselineDailyAverageKWh, 2),
                        IsUnusuallyHigh =
                            currentDayKWh >= minimumHighUsageKWh &&
                            (baselineDailyAverageKWh == 0 ||
                             (decimal)currentDayKWh >=
                             (decimal)baselineDailyAverageKWh * highUsageMultiplier)
                    };
                })
                .Where(room => room.IsUnusuallyHigh)
                .OrderByDescending(room => room.Current24HourKWh)
                .ToList();

            return Ok(new
            {
                ElectricityRatePerKWh = electricityRate,
                SavedHours = savedHours,
                TotalEquipmentPowerKW = totalEquipmentPowerKW,
                TotalEnergySavedKWh = Math.Round(totalEnergySavedKWh, 3),
                TotalCostSaved = totalCostSaved,
                Recommendations = recommendations,
                HighConsumptionRooms = highConsumption
            });
        }

        private static bool IsEnergySavingCategory(string equipmentType)
        {
            string category = equipmentType.Trim();
            return category.Contains("light", StringComparison.OrdinalIgnoreCase) ||
                   category.Contains("fan", StringComparison.OrdinalIgnoreCase) ||
                   category.Contains("air conditioning", StringComparison.OrdinalIgnoreCase) ||
                   category.Equals("AC", StringComparison.OrdinalIgnoreCase) ||
                   category.Contains("HVAC", StringComparison.OrdinalIgnoreCase);
        }
    }
}
