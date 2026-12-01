using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lexora.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UploadRequestReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CorrectionInstructions",
                table: "UploadRequests",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "CorrectionRequested",
                table: "UploadRequests",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "CorrectsRequestId",
                table: "UploadRequests",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReviewedAt",
                table: "UploadRequests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_UploadRequests_Id_MatterId",
                table: "UploadRequests",
                columns: new[] { "Id", "MatterId" });

            migrationBuilder.CreateIndex(
                name: "IX_UploadRequests_CorrectsRequestId_MatterId",
                table: "UploadRequests",
                columns: new[] { "CorrectsRequestId", "MatterId" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_UploadRequest_Review",
                table: "UploadRequests",
                sql: "(\"ReviewedAt\" IS NOT NULL OR NOT \"CorrectionRequested\") AND (\"ReviewedAt\" IS NULL OR \"DocumentId\" IS NOT NULL) AND (\"CorrectsRequestId\" IS NULL) = (\"CorrectionInstructions\" IS NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_UploadRequests_UploadRequests_CorrectsRequestId_MatterId",
                table: "UploadRequests",
                columns: new[] { "CorrectsRequestId", "MatterId" },
                principalTable: "UploadRequests",
                principalColumns: new[] { "Id", "MatterId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UploadRequests_UploadRequests_CorrectsRequestId_MatterId",
                table: "UploadRequests");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_UploadRequests_Id_MatterId",
                table: "UploadRequests");

            migrationBuilder.DropIndex(
                name: "IX_UploadRequests_CorrectsRequestId_MatterId",
                table: "UploadRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UploadRequest_Review",
                table: "UploadRequests");

            migrationBuilder.DropColumn(
                name: "CorrectionInstructions",
                table: "UploadRequests");

            migrationBuilder.DropColumn(
                name: "CorrectionRequested",
                table: "UploadRequests");

            migrationBuilder.DropColumn(
                name: "CorrectsRequestId",
                table: "UploadRequests");

            migrationBuilder.DropColumn(
                name: "ReviewedAt",
                table: "UploadRequests");
        }
    }
}
