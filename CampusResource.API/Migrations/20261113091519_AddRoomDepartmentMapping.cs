using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusResource.API.Migrations
{
    /// <inheritdoc />
    public partial class AddRoomDepartmentMapping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DepartmentId",
                table: "Rooms",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE `Departments`
                SET `DepartmentName` = 'Department of Computer Applications',
                    `DepartmentCode` = 'MCA'
                WHERE `DepartmentId` = (
                    SELECT `DepartmentId`
                    FROM (
                        SELECT `DepartmentId`
                        FROM `Departments`
                        WHERE `DepartmentCode` = 'MCA'
                           OR `DepartmentName` IN (
                               'Master of Computer Applications',
                               'Department of Computer Applications'
                           )
                        ORDER BY CASE WHEN `DepartmentCode` = 'MCA' THEN 0 ELSE 1 END,
                                 `DepartmentId`
                        LIMIT 1
                    ) AS `McaDepartment`
                );

                INSERT INTO `Departments` (`DepartmentName`, `DepartmentCode`, `Description`)
                SELECT 'Department of Computer Applications', 'MCA', NULL
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM `Departments`
                    WHERE `DepartmentCode` = 'MCA'
                       OR `DepartmentName` = 'Department of Computer Applications'
                );

                UPDATE `Departments`
                SET `DepartmentName` = 'Department of Management Studies',
                    `DepartmentCode` = 'MBA'
                WHERE `DepartmentId` = (
                    SELECT `DepartmentId`
                    FROM (
                        SELECT `DepartmentId`
                        FROM `Departments`
                        WHERE `DepartmentCode` = 'MBA'
                           OR `DepartmentName` = 'Department of Management Studies'
                        ORDER BY CASE WHEN `DepartmentCode` = 'MBA' THEN 0 ELSE 1 END,
                                 `DepartmentId`
                        LIMIT 1
                    ) AS `MbaDepartment`
                );

                INSERT INTO `Departments` (`DepartmentName`, `DepartmentCode`, `Description`)
                SELECT 'Department of Management Studies', 'MBA', NULL
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM `Departments`
                    WHERE `DepartmentCode` = 'MBA'
                       OR `DepartmentName` = 'Department of Management Studies'
                );

                UPDATE `Rooms` AS `room`
                INNER JOIN `Buildings` AS `building`
                    ON `building`.`BuildingId` = `room`.`BuildingId`
                SET `room`.`DepartmentId` = `building`.`DepartmentId`;

                UPDATE `Rooms` AS `room`
                INNER JOIN `Departments` AS `department`
                    ON `department`.`DepartmentCode` = 'MBA'
                SET `room`.`DepartmentId` = `department`.`DepartmentId`
                WHERE UPPER(`room`.`RoomName`)
                    REGEXP '(^|[^[:alnum:]])MBA([^[:alnum:]]|$)';

                UPDATE `Rooms` AS `room`
                INNER JOIN `Departments` AS `department`
                    ON `department`.`DepartmentCode` = 'MCA'
                SET `room`.`DepartmentId` = `department`.`DepartmentId`
                WHERE UPPER(`room`.`RoomName`)
                    REGEXP '(^|[^[:alnum:]])MCA([^[:alnum:]]|$)';
                """);

            migrationBuilder.AlterColumn<int>(
                name: "DepartmentId",
                table: "Rooms",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Rooms_DepartmentId",
                table: "Rooms",
                column: "DepartmentId");

            migrationBuilder.AddForeignKey(
                name: "FK_Rooms_Departments_DepartmentId",
                table: "Rooms",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "DepartmentId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Rooms_Departments_DepartmentId",
                table: "Rooms");

            migrationBuilder.DropIndex(
                name: "IX_Rooms_DepartmentId",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "Rooms");
        }
    }
}
