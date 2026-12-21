using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taskplanner.infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MilestoneTasks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LINKED_TASK_ID",
                table: "TP_TASKMILESTONE",
                type: "RAW(16)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PARENT_TASK_ID",
                table: "TP_PLANNERTASK",
                type: "RAW(16)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LINKED_TASK_ID",
                table: "TP_TASKMILESTONE");

            migrationBuilder.DropColumn(
                name: "PARENT_TASK_ID",
                table: "TP_PLANNERTASK");
        }
    }
}
