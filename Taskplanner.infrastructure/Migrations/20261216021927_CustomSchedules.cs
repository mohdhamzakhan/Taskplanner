using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taskplanner.infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CustomSchedules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "INTERVAL_COUNT",
                table: "TP_RECURRINGACTIVITY",
                type: "NUMBER(10)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "INTERVAL_UNIT",
                table: "TP_RECURRINGACTIVITY",
                type: "NVARCHAR2(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MONTHS",
                table: "TP_RECURRINGACTIVITY",
                type: "NVARCHAR2(40)",
                maxLength: 40,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "INTERVAL_COUNT",
                table: "TP_RECURRINGACTIVITY");

            migrationBuilder.DropColumn(
                name: "INTERVAL_UNIT",
                table: "TP_RECURRINGACTIVITY");

            migrationBuilder.DropColumn(
                name: "MONTHS",
                table: "TP_RECURRINGACTIVITY");
        }
    }
}
