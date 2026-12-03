using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace UnidadPastoral.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPublisherAccess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PublisherAccounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Auth0Subject = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Role = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PublisherAccounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PublisherParishAssignments",
                columns: table => new
                {
                    PublisherAccountId = table.Column<int>(type: "integer", nullable: false),
                    ParishId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PublisherParishAssignments", x => new { x.PublisherAccountId, x.ParishId });
                    table.ForeignKey(
                        name: "FK_PublisherParishAssignments_Parishes_ParishId",
                        column: x => x.ParishId,
                        principalTable: "Parishes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PublisherParishAssignments_PublisherAccounts_PublisherAccou~",
                        column: x => x.PublisherAccountId,
                        principalTable: "PublisherAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PublisherAccounts_Auth0Subject",
                table: "PublisherAccounts",
                column: "Auth0Subject",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PublisherParishAssignments_ParishId",
                table: "PublisherParishAssignments",
                column: "ParishId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PublisherParishAssignments");

            migrationBuilder.DropTable(
                name: "PublisherAccounts");
        }
    }
}
