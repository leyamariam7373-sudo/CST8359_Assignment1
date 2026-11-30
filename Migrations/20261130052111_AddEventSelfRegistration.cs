using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CST8359_Assignment1.Migrations
{
    /// <inheritdoc />
    public partial class AddEventSelfRegistration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Attendees_EventId",
                table: "Attendees");

            migrationBuilder.AddColumn<string>(
                name: "IdentityUserId",
                table: "Attendees",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attendees_EventId_IdentityUserId",
                table: "Attendees",
                columns: new[] { "EventId", "IdentityUserId" },
                unique: true,
                filter: "[IdentityUserId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Attendees_EventId_IdentityUserId",
                table: "Attendees");

            migrationBuilder.DropColumn(
                name: "IdentityUserId",
                table: "Attendees");

            migrationBuilder.CreateIndex(
                name: "IX_Attendees_EventId",
                table: "Attendees",
                column: "EventId");
        }
    }
}
