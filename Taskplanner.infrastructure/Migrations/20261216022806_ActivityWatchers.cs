using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taskplanner.infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ActivityWatchers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "WATCHERS",
                table: "TP_RECURRINGACTIVITY",
                type: "NVARCHAR2(2000)",
                maxLength: 2000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WATCHERS",
                table: "TP_RECURRINGACTIVITY");
        }
    }
}
