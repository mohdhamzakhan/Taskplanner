using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taskplanner.infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RecurringAndMilestones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ASSIGNEE_NAME",
                table: "TP_TASKMILESTONE",
                type: "NVARCHAR2(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ASSIGNEE_UID",
                table: "TP_TASKMILESTONE",
                type: "NVARCHAR2(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DEADLINE",
                table: "TP_TASKMILESTONE",
                type: "TIMESTAMP(7)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "STATUS",
                table: "TP_TASKMILESTONE",
                type: "NVARCHAR2(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Pending");

            migrationBuilder.AddColumn<Guid>(
                name: "RECURRING_ACTIVITY_ID",
                table: "TP_PLANNERTASK",
                type: "RAW(16)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RECURRING_DUE_DATE",
                table: "TP_PLANNERTASK",
                type: "TIMESTAMP(7)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TP_RECURRINGACTIVITY",
                columns: table => new
                {
                    ACTIVITY_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TITLE = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: false),
                    FREQUENCY = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    FIRST_DUE_DATE = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    ASSIGNEE_UID = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    ASSIGNEE_NAME = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: false),
                    CREATED_BY_UID = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    CREATED_BY_NAME = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: false),
                    CREATED_AT = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TP_RECURRINGACTIVITY", x => x.ACTIVITY_ID);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TP_RECURRINGACTIVITY");

            migrationBuilder.DropColumn(
                name: "ASSIGNEE_NAME",
                table: "TP_TASKMILESTONE");

            migrationBuilder.DropColumn(
                name: "ASSIGNEE_UID",
                table: "TP_TASKMILESTONE");

            migrationBuilder.DropColumn(
                name: "DEADLINE",
                table: "TP_TASKMILESTONE");

            migrationBuilder.DropColumn(
                name: "STATUS",
                table: "TP_TASKMILESTONE");

            migrationBuilder.DropColumn(
                name: "RECURRING_ACTIVITY_ID",
                table: "TP_PLANNERTASK");

            migrationBuilder.DropColumn(
                name: "RECURRING_DUE_DATE",
                table: "TP_PLANNERTASK");
        }
    }
}
