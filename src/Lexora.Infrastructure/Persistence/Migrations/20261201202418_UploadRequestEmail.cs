using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lexora.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UploadRequestEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EmailAttempts",
                table: "UploadRequests",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EmailFailedAt",
                table: "UploadRequests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EmailSentAt",
                table: "UploadRequests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EncryptedEmailToken",
                table: "UploadRequests",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "NextEmailAt",
                table: "UploadRequests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecipientEmail",
                table: "UploadRequests",
                type: "character varying(254)",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReminderSentAt",
                table: "UploadRequests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UploadRequests_NextEmailAt",
                table: "UploadRequests",
                column: "NextEmailAt",
                filter: "\"NextEmailAt\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_UploadRequest_EmailQueue",
                table: "UploadRequests",
                sql: "(\"NextEmailAt\" IS NULL) = (\"EncryptedEmailToken\" IS NULL) AND (\"NextEmailAt\" IS NULL OR \"RecipientEmail\" IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UploadRequests_NextEmailAt",
                table: "UploadRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UploadRequest_EmailQueue",
                table: "UploadRequests");

            migrationBuilder.DropColumn(
                name: "EmailAttempts",
                table: "UploadRequests");

            migrationBuilder.DropColumn(
                name: "EmailFailedAt",
                table: "UploadRequests");

            migrationBuilder.DropColumn(
                name: "EmailSentAt",
                table: "UploadRequests");

            migrationBuilder.DropColumn(
                name: "EncryptedEmailToken",
                table: "UploadRequests");

            migrationBuilder.DropColumn(
                name: "NextEmailAt",
                table: "UploadRequests");

            migrationBuilder.DropColumn(
                name: "RecipientEmail",
                table: "UploadRequests");

            migrationBuilder.DropColumn(
                name: "ReminderSentAt",
                table: "UploadRequests");
        }
    }
}
