using CampusResource.API.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusResource.API.Data
{
    public class CampusDbContext : DbContext
    {
        public CampusDbContext(
            DbContextOptions<CampusDbContext> options)
            : base(options)
        {
        }

        // Existing database tables

        public DbSet<Department> Departments => Set<Department>();

        public DbSet<Building> Buildings => Set<Building>();

        public DbSet<Room> Rooms => Set<Room>();

        public DbSet<Equipment> Equipment => Set<Equipment>();

        public DbSet<EnergyRecord> EnergyRecords => Set<EnergyRecord>();

        public DbSet<Alert> Alerts => Set<Alert>();

        // New authentication tables

        public DbSet<AppUser> AppUsers => Set<AppUser>();

        public DbSet<RegistrationRequest> RegistrationRequests
            => Set<RegistrationRequest>();

        public DbSet<PasswordResetToken> PasswordResetTokens
            => Set<PasswordResetToken>();

        public DbSet<RoomReallocationRequest> RoomReallocationRequests
            => Set<RoomReallocationRequest>();

        public DbSet<RoomOccupant> RoomOccupants => Set<RoomOccupant>();

        public DbSet<MaintenanceReport> MaintenanceReports
            => Set<MaintenanceReport>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Department
            modelBuilder.Entity<Department>()
                .ToTable("Departments")
                .HasKey(d => d.DepartmentId);

            // Building
            modelBuilder.Entity<Building>()
                .ToTable("Buildings")
                .HasKey(b => b.BuildingId);

            // Room
            modelBuilder.Entity<Room>(entity =>
            {
                entity.ToTable("Rooms");
                entity.HasKey(room => room.RoomId);
                entity.HasOne(room => room.Department)
                    .WithMany(department => department.Rooms)
                    .HasForeignKey(room => room.DepartmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Equipment
            modelBuilder.Entity<Equipment>()
                .ToTable("Equipment")
                .HasKey(e => e.EquipmentId);

            // Energy Records
            modelBuilder.Entity<EnergyRecord>()
                .ToTable("EnergyRecords")
                .HasKey(e => e.EnergyRecordId);

            // Alerts
            modelBuilder.Entity<Alert>()
                .ToTable("Alerts")
                .HasKey(a => a.AlertId);

            // Application Users
            modelBuilder.Entity<AppUser>(entity =>
            {
                entity.ToTable("AppUsers");

                entity.HasKey(u => u.AppUserId);

                entity.HasIndex(u => u.Email)
                    .IsUnique();

                entity.HasIndex(u => u.Username)
                    .IsUnique();

                entity.HasIndex(u => u.EmployeeId)
                    .IsUnique();
            });

            // Registration Requests
            modelBuilder.Entity<RegistrationRequest>(entity =>
            {
                entity.ToTable("RegistrationRequests");

                entity.HasKey(r => r.RegistrationRequestId);

                entity.HasIndex(r => r.Email);

                entity.HasIndex(r => r.Status);
            });

            // Password Reset Tokens
            modelBuilder.Entity<PasswordResetToken>(entity =>
            {
                entity.ToTable("PasswordResetTokens");

                entity.HasKey(t => t.PasswordResetTokenId);

                entity.HasIndex(t => t.TokenHash)
                    .IsUnique();

                entity.HasOne(t => t.AppUser)
                    .WithMany()
                    .HasForeignKey(t => t.AppUserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<RoomReallocationRequest>(entity =>
            {
                entity.ToTable("RoomReallocationRequests");
                entity.HasKey(request => request.RoomReallocationRequestId);
                entity.HasIndex(request => request.Status);
                entity.HasIndex(request => request.SourceRoomId);

                entity.HasOne(request => request.SourceRoom)
                    .WithMany()
                    .HasForeignKey(request => request.SourceRoomId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(request => request.TargetRoom)
                    .WithMany()
                    .HasForeignKey(request => request.TargetRoomId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(request => request.RequestedByUser)
                    .WithMany()
                    .HasForeignKey(request => request.RequestedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(request => request.ReviewedByUser)
                    .WithMany()
                    .HasForeignKey(request => request.ReviewedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<RoomOccupant>(entity =>
            {
                entity.ToTable("RoomOccupants");
                entity.HasKey(occupant => occupant.RoomOccupantId);
                entity.HasIndex(occupant => occupant.CampusId)
                    .IsUnique();
                entity.HasIndex(occupant => new
                {
                    occupant.RoomId,
                    occupant.IsPresent
                });

                entity.HasOne(occupant => occupant.Room)
                    .WithMany(room => room.Occupants)
                    .HasForeignKey(occupant => occupant.RoomId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<MaintenanceReport>(entity =>
            {
                entity.ToTable("MaintenanceReports");
                entity.HasKey(report => report.MaintenanceReportId);
                entity.HasIndex(report => report.Status);
                entity.HasIndex(report => report.EquipmentId);
                entity.Property(report => report.ExpectedRepairDurationHours)
                    .HasPrecision(10, 2);

                entity.HasOne(report => report.Equipment)
                    .WithMany()
                    .HasForeignKey(report => report.EquipmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(report => report.ReportedByUser)
                    .WithMany()
                    .HasForeignKey(report => report.ReportedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(report => report.ApprovedByUser)
                    .WithMany()
                    .HasForeignKey(report => report.ApprovedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
