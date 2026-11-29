using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lexora.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SignatureEmailDelivery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeliveryFailedAt",
                table: "SignatureRequests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SentAt",
                table: "SignatureRequests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Attempts",
                table: "EmailOutbox",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "NextAttemptAt",
                table: "EmailOutbox",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeliveryFailedAt",
                table: "SignatureRequests");

            migrationBuilder.DropColumn(
                name: "SentAt",
                table: "SignatureRequests");

            migrationBuilder.DropColumn(
                name: "Attempts",
                table: "EmailOutbox");

            migrationBuilder.DropColumn(
                name: "NextAttemptAt",
                table: "EmailOutbox");
        }
    }
}
