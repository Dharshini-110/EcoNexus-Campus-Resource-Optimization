using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusResource.API.Migrations
{
    /// <inheritdoc />
    public partial class AddRoomOccupancy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CurrentOccupancy",
                table: "Rooms",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(
                """
                UPDATE `Rooms`
                SET `CurrentOccupancy` = CASE WHEN `IsOccupied` = 1 THEN 1 ELSE 0 END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CurrentOccupancy",
                table: "Rooms");
        }
    }
}
