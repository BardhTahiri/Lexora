using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lexora.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdminSigning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "SignatureRequestId",
                table: "SignedRecords",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "AdminUserId",
                table: "SignedRecords",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SignedRecords_AdminUserId",
                table: "SignedRecords",
                column: "AdminUserId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SignedRecord_SignerSource",
                table: "SignedRecords",
                sql: "(\"SignatureRequestId\" IS NULL) <> (\"AdminUserId\" IS NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_SignedRecords_AspNetUsers_AdminUserId",
                table: "SignedRecords",
                column: "AdminUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DO $$ BEGIN IF EXISTS (SELECT 1 FROM \"SignedRecords\" WHERE \"AdminUserId\" IS NOT NULL) THEN RAISE EXCEPTION 'Remove Admin-signed records before rolling back AdminSigning'; END IF; END $$;");

            migrationBuilder.DropForeignKey(
                name: "FK_SignedRecords_AspNetUsers_AdminUserId",
                table: "SignedRecords");

            migrationBuilder.DropIndex(
                name: "IX_SignedRecords_AdminUserId",
                table: "SignedRecords");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SignedRecord_SignerSource",
                table: "SignedRecords");

            migrationBuilder.DropColumn(
                name: "AdminUserId",
                table: "SignedRecords");

            migrationBuilder.AlterColumn<Guid>(
                name: "SignatureRequestId",
                table: "SignedRecords",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
