using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UnidadPastoral.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWeeklyRecurrenceEndDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "RecurrenceEndDate",
                table: "CalendarEvents",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RecurrenceEndDate",
                table: "CalendarEvents");
        }
    }
}
