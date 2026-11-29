using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lexora.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DocumentVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RootId",
                table: "Documents",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "Documents",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Existing PDFs become version 1 of their own document family.
            migrationBuilder.Sql("UPDATE \"Documents\" SET \"RootId\" = \"Id\", \"Version\" = 1");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Documents_Id_MatterId",
                table: "Documents",
                columns: new[] { "Id", "MatterId" });

            migrationBuilder.CreateIndex(
                name: "IX_Documents_RootId_MatterId",
                table: "Documents",
                columns: new[] { "RootId", "MatterId" });

            migrationBuilder.CreateIndex(
                name: "IX_Documents_RootId_Version",
                table: "Documents",
                columns: new[] { "RootId", "Version" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Document_Version",
                table: "Documents",
                sql: "(\"Version\" = 1 AND \"RootId\" = \"Id\") OR (\"Version\" > 1 AND \"RootId\" <> \"Id\")");

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_Documents_RootId_MatterId",
                table: "Documents",
                columns: new[] { "RootId", "MatterId" },
                principalTable: "Documents",
                principalColumns: new[] { "Id", "MatterId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Documents_RootId_MatterId",
                table: "Documents");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Documents_Id_MatterId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_RootId_MatterId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_RootId_Version",
                table: "Documents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Document_Version",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "RootId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Documents");
        }
    }
}
