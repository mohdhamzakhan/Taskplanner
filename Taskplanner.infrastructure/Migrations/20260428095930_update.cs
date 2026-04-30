using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taskplanner.infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class update : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CATEGORY",
                table: "TP_PLANNERTASK",
                type: "NVARCHAR2(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CHROMA_DOCUMENT_ID",
                table: "TP_PLANNERTASK",
                type: "NVARCHAR2(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DEPARTMENT",
                table: "TP_PLANNERTASK",
                type: "NVARCHAR2(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FOLLOW_UP_DATE",
                table: "TP_PLANNERTASK",
                type: "TIMESTAMP(7)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IS_AI_GENERATED",
                table: "TP_PLANNERTASK",
                type: "NUMBER(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "START_DATE",
                table: "TP_PLANNERTASK",
                type: "TIMESTAMP(7)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.CreateTable(
                name: "TP_TASKCOMMENT",
                columns: table => new
                {
                    COMMENT_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TASK_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    AUTHOR_UID = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    AUTHOR_NAME = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: false),
                    CONTENT = table.Column<string>(type: "CLOB", nullable: false),
                    PREV_STATUS = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    NEW_STATUS = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    IS_STATUS_UPDATE = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    CREATED_AT = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TP_TASKCOMMENT", x => x.COMMENT_ID);
                    table.ForeignKey(
                        name: "FK_TP_TASKCOMMENT_TP_PLANNERTASK_TASK_ID",
                        column: x => x.TASK_ID,
                        principalTable: "TP_PLANNERTASK",
                        principalColumn: "TASK_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TP_TASKWATCHER",
                columns: table => new
                {
                    WATCHER_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TASK_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    LDAP_UID = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    DISPLAY_NAME = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: false),
                    ADDED_AT = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TP_TASKWATCHER", x => x.WATCHER_ID);
                    table.ForeignKey(
                        name: "FK_TP_TASKWATCHER_TP_PLANNERTASK_TASK_ID",
                        column: x => x.TASK_ID,
                        principalTable: "TP_PLANNERTASK",
                        principalColumn: "TASK_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TP_USERCHROMACOLLECTIONS",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    LDAP_UID = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    COLLECTION_ID = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    COLLECTION_NAME = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: false),
                    USER_EMAIL_HASH = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    REGISTERED_AT = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LAST_SYNCED_AT = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TP_USERCHROMACOLLECTIONS", x => x.ID);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TP_TASKCOMMENT_TASK_ID",
                table: "TP_TASKCOMMENT",
                column: "TASK_ID");

            migrationBuilder.CreateIndex(
                name: "IX_TP_TASKWATCHER_TASK_ID_LDAP_UID",
                table: "TP_TASKWATCHER",
                columns: new[] { "TASK_ID", "LDAP_UID" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TP_USERCHROMACOLLECTIONS_LDAP_UID",
                table: "TP_USERCHROMACOLLECTIONS",
                column: "LDAP_UID",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TP_TASKCOMMENT");

            migrationBuilder.DropTable(
                name: "TP_TASKWATCHER");

            migrationBuilder.DropTable(
                name: "TP_USERCHROMACOLLECTIONS");

            migrationBuilder.DropColumn(
                name: "CATEGORY",
                table: "TP_PLANNERTASK");

            migrationBuilder.DropColumn(
                name: "CHROMA_DOCUMENT_ID",
                table: "TP_PLANNERTASK");

            migrationBuilder.DropColumn(
                name: "DEPARTMENT",
                table: "TP_PLANNERTASK");

            migrationBuilder.DropColumn(
                name: "FOLLOW_UP_DATE",
                table: "TP_PLANNERTASK");

            migrationBuilder.DropColumn(
                name: "IS_AI_GENERATED",
                table: "TP_PLANNERTASK");

            migrationBuilder.DropColumn(
                name: "START_DATE",
                table: "TP_PLANNERTASK");
        }
    }
}
