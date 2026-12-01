using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lexora.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdminNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AdminNotifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MatterId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ReadAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminNotifications", x => x.Id);
                    table.CheckConstraint("CK_AdminNotification_Kind", "\"Kind\" IN ('client-uploaded', 'client-signed')");
                    table.ForeignKey(
                        name: "FK_AdminNotifications_Matters_MatterId",
                        column: x => x.MatterId,
                        principalTable: "Matters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdminNotifications_CreatedAt_Id",
                table: "AdminNotifications",
                columns: new[] { "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_AdminNotifications_Kind_SourceId",
                table: "AdminNotifications",
                columns: new[] { "Kind", "SourceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdminNotifications_MatterId",
                table: "AdminNotifications",
                column: "MatterId");

            migrationBuilder.CreateIndex(
                name: "IX_AdminNotifications_ReadAt",
                table: "AdminNotifications",
                column: "ReadAt",
                filter: "\"ReadAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdminNotifications");
        }
    }
}
