using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taskplanner.infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    AuditLogId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    UserUid = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    UserName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Action = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Path = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    StatusCode = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    IpAddress = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.AuditLogId);
                });

            migrationBuilder.CreateTable(
                name: "AuditTrails",
                columns: table => new
                {
                    AuditTrailId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    UserUid = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    UserName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    EntityName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    TaskId = table.Column<string>(type: "NVARCHAR2(36)", maxLength: 36, nullable: true),
                    Operation = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    Changes = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditTrails", x => x.AuditTrailId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserUid_CreatedAt",
                table: "AuditLogs",
                columns: new[] { "UserUid", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditTrails_TaskId",
                table: "AuditTrails",
                column: "TaskId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "AuditTrails");
        }
    }
}
