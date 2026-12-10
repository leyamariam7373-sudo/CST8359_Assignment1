using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CST8359_Assignment1.Migrations
{
    /// <inheritdoc />
    public partial class Assignment3_UserIdAndOrganizer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Attendees_EventId_IdentityUserId",
                table: "Attendees");

            migrationBuilder.RenameColumn(
                name: "IdentityUserId",
                table: "Attendees",
                newName: "UserId");

            migrationBuilder.AddColumn<string>(
                name: "OrganizerUserId",
                table: "Events",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attendees_EventId_UserId",
                table: "Attendees",
                columns: new[] { "EventId", "UserId" },
                unique: true,
                filter: "[UserId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Attendees_EventId_UserId",
                table: "Attendees");

            migrationBuilder.DropColumn(
                name: "OrganizerUserId",
                table: "Events");

            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "Attendees",
                newName: "IdentityUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Attendees_EventId_IdentityUserId",
                table: "Attendees",
                columns: new[] { "EventId", "IdentityUserId" },
                unique: true,
                filter: "[IdentityUserId] IS NOT NULL");
        }
    }
}