using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HikeConnect.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddApplicantComment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ParticipationRequests_TripId",
                table: "ParticipationRequests");

            migrationBuilder.AddColumn<string>(
                name: "ApplicantComment",
                table: "ParticipationRequests",
                type: "character varying(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ParticipationRequests_TripId_UserId",
                table: "ParticipationRequests",
                columns: new[] { "TripId", "UserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ParticipationRequests_TripId_UserId",
                table: "ParticipationRequests");

            migrationBuilder.DropColumn(
                name: "ApplicantComment",
                table: "ParticipationRequests");

            migrationBuilder.CreateIndex(
                name: "IX_ParticipationRequests_TripId",
                table: "ParticipationRequests",
                column: "TripId");
        }
    }
}
