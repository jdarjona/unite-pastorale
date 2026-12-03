using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UnidadPastoral.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWeeklyCalendarRecurrence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsWeeklyRecurring",
                table: "CalendarEvents",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                table: "CalendarEvents",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Europe/Brussels");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsWeeklyRecurring",
                table: "CalendarEvents");

            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                table: "CalendarEvents");
        }
    }
}
