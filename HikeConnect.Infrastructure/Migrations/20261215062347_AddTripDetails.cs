using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HikeConnect.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTripDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "EndAt",
                table: "Trips",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Filters",
                table: "Trips",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequiredPace",
                table: "Trips",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EndAt",
                table: "Trips");

            migrationBuilder.DropColumn(
                name: "Filters",
                table: "Trips");

            migrationBuilder.DropColumn(
                name: "RequiredPace",
                table: "Trips");
        }
    }
}
