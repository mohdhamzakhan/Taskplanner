using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taskplanner.infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TP_PLANNERTASK",
                columns: table => new
                {
                    TASK_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TITLE = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: false),
                    DESCRIPTION = table.Column<string>(type: "CLOB", nullable: true),
                    DEADLINE = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    PRIORITY = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    STATUS = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    CREATED_BY_UID = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    CREATED_BY_NAME = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: false),
                    ASSIGNEE_UID = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    ASSIGNEE_NAME = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    ASSIGNEE_OTHER_NAME = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    IS_OTHER_ASSIGNEE = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    CREATED_AT = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    UPDATED_AT = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TP_PLANNERTASK", x => x.TASK_ID);
                });

            migrationBuilder.CreateTable(
                name: "TP_TASKALERT",
                columns: table => new
                {
                    ALERT_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TASK_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ALERT_TYPE = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    SENT_TO_UID = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    SENT_TO_EMAIL = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: false),
                    SENT_AT = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    IS_SUCCESS = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ERROR_MESSAGE = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TP_TASKALERT", x => x.ALERT_ID);
                    table.ForeignKey(
                        name: "FK_TP_TASKALERT_TP_PLANNERTASK_TASK_ID",
                        column: x => x.TASK_ID,
                        principalTable: "TP_PLANNERTASK",
                        principalColumn: "TASK_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TP_TASKDELEGATION",
                columns: table => new
                {
                    DELEGATION_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TASK_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    FROM_UID = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    FROM_NAME = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: false),
                    TO_UID = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    TO_NAME = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    TO_OTHER_NAME = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    IS_OTHER_ASSIGNEE = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    CHAIN_LEVEL = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    DELEGATED_AT = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    NOTES = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TP_TASKDELEGATION", x => x.DELEGATION_ID);
                    table.ForeignKey(
                        name: "FK_TP_TASKDELEGATION_TP_PLANNERTASK_TASK_ID",
                        column: x => x.TASK_ID,
                        principalTable: "TP_PLANNERTASK",
                        principalColumn: "TASK_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TP_TASKALERT_TASK_ID",
                table: "TP_TASKALERT",
                column: "TASK_ID");

            migrationBuilder.CreateIndex(
                name: "IX_TP_TASKDELEGATION_TASK_ID",
                table: "TP_TASKDELEGATION",
                column: "TASK_ID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TP_TASKALERT");

            migrationBuilder.DropTable(
                name: "TP_TASKDELEGATION");

            migrationBuilder.DropTable(
                name: "TP_PLANNERTASK");
        }
    }
}
