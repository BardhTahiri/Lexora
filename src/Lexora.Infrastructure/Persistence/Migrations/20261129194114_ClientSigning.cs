using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lexora.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ClientSigning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SignedAt",
                table: "SignatureRequests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "StartedAt",
                table: "SignatureRequests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SignedRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SignatureRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    MatterId = table.Column<Guid>(type: "uuid", nullable: false),
                    SignerName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    TypedSignature = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    SignedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OriginalSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SignedSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Content = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SignedRecords", x => x.Id);
                    table.CheckConstraint("CK_SignedRecord_Content", "octet_length(\"Content\") > 0");
                    table.ForeignKey(
                        name: "FK_SignedRecords_Documents_DocumentId_MatterId",
                        columns: x => new { x.DocumentId, x.MatterId },
                        principalTable: "Documents",
                        principalColumns: new[] { "Id", "MatterId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SignedRecords_SignatureRequests_SignatureRequestId",
                        column: x => x.SignatureRequestId,
                        principalTable: "SignatureRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SignedRecords_DocumentId_MatterId",
                table: "SignedRecords",
                columns: new[] { "DocumentId", "MatterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SignedRecords_SignatureRequestId",
                table: "SignedRecords",
                column: "SignatureRequestId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SignedRecords");

            migrationBuilder.DropColumn(
                name: "SignedAt",
                table: "SignatureRequests");

            migrationBuilder.DropColumn(
                name: "StartedAt",
                table: "SignatureRequests");
        }
    }
}
