using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lexora.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SignatureViewed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ViewedAt",
                table: "SignatureRequests",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ViewedAt",
                table: "SignatureRequests");
        }
    }
}
