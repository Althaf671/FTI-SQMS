using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FTI.SQMS.Web.Infrastructures.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class RenewTablePendingFileDeletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_PendingFileDeletions",
                table: "PendingFileDeletions");

            migrationBuilder.RenameTable(
                name: "PendingFileDeletions",
                newName: "pending_file_deletion");

            migrationBuilder.RenameColumn(
                name: "ScheduledDeleteAt",
                table: "pending_file_deletion",
                newName: "scheduled_delete_at");

            migrationBuilder.RenameColumn(
                name: "RetryCount",
                table: "pending_file_deletion",
                newName: "retry_count");

            migrationBuilder.RenameColumn(
                name: "PublicId",
                table: "pending_file_deletion",
                newName: "public_id");

            migrationBuilder.RenameColumn(
                name: "MarkedAt",
                table: "pending_file_deletion",
                newName: "marked_at");

            migrationBuilder.RenameColumn(
                name: "LastError",
                table: "pending_file_deletion",
                newName: "last_error");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "pending_file_deletion",
                newName: "pending_file_deletion_id");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "scheduled_delete_at",
                table: "pending_file_deletion",
                type: "timestamptz",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<int>(
                name: "retry_count",
                table: "pending_file_deletion",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "public_id",
                table: "pending_file_deletion",
                type: "character varying(255)",
                maxLength: 255,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "marked_at",
                table: "pending_file_deletion",
                type: "timestamptz",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "last_error",
                table: "pending_file_deletion",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "pending_file_deletion_id",
                table: "pending_file_deletion",
                type: "character varying(26)",
                maxLength: 26,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddPrimaryKey(
                name: "PK_pending_file_deletion",
                table: "pending_file_deletion",
                column: "pending_file_deletion_id");

            migrationBuilder.CreateIndex(
                name: "IX_pending_file_deletion_public_id",
                table: "pending_file_deletion",
                column: "public_id");

            migrationBuilder.CreateIndex(
                name: "IX_pending_file_deletion_scheduled_delete_at",
                table: "pending_file_deletion",
                column: "scheduled_delete_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_pending_file_deletion",
                table: "pending_file_deletion");

            migrationBuilder.DropIndex(
                name: "IX_pending_file_deletion_public_id",
                table: "pending_file_deletion");

            migrationBuilder.DropIndex(
                name: "IX_pending_file_deletion_scheduled_delete_at",
                table: "pending_file_deletion");

            migrationBuilder.RenameTable(
                name: "pending_file_deletion",
                newName: "PendingFileDeletions");

            migrationBuilder.RenameColumn(
                name: "scheduled_delete_at",
                table: "PendingFileDeletions",
                newName: "ScheduledDeleteAt");

            migrationBuilder.RenameColumn(
                name: "retry_count",
                table: "PendingFileDeletions",
                newName: "RetryCount");

            migrationBuilder.RenameColumn(
                name: "public_id",
                table: "PendingFileDeletions",
                newName: "PublicId");

            migrationBuilder.RenameColumn(
                name: "marked_at",
                table: "PendingFileDeletions",
                newName: "MarkedAt");

            migrationBuilder.RenameColumn(
                name: "last_error",
                table: "PendingFileDeletions",
                newName: "LastError");

            migrationBuilder.RenameColumn(
                name: "pending_file_deletion_id",
                table: "PendingFileDeletions",
                newName: "Id");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "ScheduledDeleteAt",
                table: "PendingFileDeletions",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamptz");

            migrationBuilder.AlterColumn<int>(
                name: "RetryCount",
                table: "PendingFileDeletions",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "PublicId",
                table: "PendingFileDeletions",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(255)",
                oldMaxLength: 255);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "MarkedAt",
                table: "PendingFileDeletions",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamptz");

            migrationBuilder.AlterColumn<string>(
                name: "LastError",
                table: "PendingFileDeletions",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Id",
                table: "PendingFileDeletions",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(26)",
                oldMaxLength: 26);

            migrationBuilder.AddPrimaryKey(
                name: "PK_PendingFileDeletions",
                table: "PendingFileDeletions",
                column: "Id");
        }
    }
}
