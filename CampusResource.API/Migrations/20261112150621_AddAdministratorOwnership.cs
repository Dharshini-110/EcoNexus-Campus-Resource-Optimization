using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusResource.API.Migrations
{
    /// <inheritdoc />
    public partial class AddAdministratorOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPrimaryAdministrator",
                table: "AppUsers",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql(
                """
                UPDATE `AppUsers`
                SET `IsPrimaryAdministrator` = 1
                WHERE `AppUserId` = (
                    SELECT `AppUserId`
                    FROM (
                        SELECT `AppUserId`
                        FROM `AppUsers`
                        WHERE `Role` = 'Administrator' AND `IsActive` = 1
                        ORDER BY `CreatedAt`, `AppUserId`
                        LIMIT 1
                    ) AS `PrimaryAdministrator`
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsPrimaryAdministrator",
                table: "AppUsers");
        }
    }
}
