using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taskplanner.infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class add_Milestones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TP_TASKMILESTONE",
                columns: table => new
                {
                    MILESTONE_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TASK_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TITLE = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: false),
                    TARGET_DATE = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    COMPLETED_AT = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TP_TASKMILESTONE", x => x.MILESTONE_ID);
                    table.ForeignKey(
                        name: "FK_TP_TASKMILESTONE_TP_PLANNERTASK_TASK_ID",
                        column: x => x.TASK_ID,
                        principalTable: "TP_PLANNERTASK",
                        principalColumn: "TASK_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TP_TASKMILESTONE_TASK_ID",
                table: "TP_TASKMILESTONE",
                column: "TASK_ID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TP_TASKMILESTONE");
        }
    }
}
