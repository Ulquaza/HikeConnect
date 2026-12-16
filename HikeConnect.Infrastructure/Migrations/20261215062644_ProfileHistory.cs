using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HikeConnect.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ProfileHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BehavioralProfiles_UserId",
                table: "BehavioralProfiles");

            migrationBuilder.CreateIndex(
                name: "IX_BehavioralProfiles_UserId",
                table: "BehavioralProfiles",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BehavioralProfiles_UserId",
                table: "BehavioralProfiles");

            migrationBuilder.CreateIndex(
                name: "IX_BehavioralProfiles_UserId",
                table: "BehavioralProfiles",
                column: "UserId",
                unique: true);
        }
    }
}
