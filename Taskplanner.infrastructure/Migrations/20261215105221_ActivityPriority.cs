using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taskplanner.infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ActivityPriority : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CATEGORY",
                table: "TP_RECURRINGACTIVITY",
                type: "NVARCHAR2(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DEPARTMENT",
                table: "TP_RECURRINGACTIVITY",
                type: "NVARCHAR2(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FOLLOW_UP_DAYS_BEFORE",
                table: "TP_RECURRINGACTIVITY",
                type: "NUMBER(10)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PRIORITY",
                table: "TP_RECURRINGACTIVITY",
                type: "NVARCHAR2(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Medium");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CATEGORY",
                table: "TP_RECURRINGACTIVITY");

            migrationBuilder.DropColumn(
                name: "DEPARTMENT",
                table: "TP_RECURRINGACTIVITY");

            migrationBuilder.DropColumn(
                name: "FOLLOW_UP_DAYS_BEFORE",
                table: "TP_RECURRINGACTIVITY");

            migrationBuilder.DropColumn(
                name: "PRIORITY",
                table: "TP_RECURRINGACTIVITY");
        }
    }
}
