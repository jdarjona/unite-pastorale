using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UnidadPastoral.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class LinkPostsToCalendar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PostId",
                table: "CalendarEvents",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CalendarEvents_PostId",
                table: "CalendarEvents",
                column: "PostId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CalendarEvents_Posts_PostId",
                table: "CalendarEvents",
                column: "PostId",
                principalTable: "Posts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CalendarEvents_Posts_PostId",
                table: "CalendarEvents");

            migrationBuilder.DropIndex(
                name: "IX_CalendarEvents_PostId",
                table: "CalendarEvents");

            migrationBuilder.DropColumn(
                name: "PostId",
                table: "CalendarEvents");
        }
    }
}
