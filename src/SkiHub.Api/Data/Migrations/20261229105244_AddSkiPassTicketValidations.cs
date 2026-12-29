using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkiHub.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSkiPassTicketValidations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SkiPassTicketValidations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TicketId = table.Column<int>(type: "int", nullable: false),
                    ValidatedDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ValidatedByUserId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SkiPassTicketValidations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SkiPassTicketValidations_SkiPassTickets_TicketId",
                        column: x => x.TicketId,
                        principalTable: "SkiPassTickets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SkiPassTicketValidations_Users_ValidatedByUserId",
                        column: x => x.ValidatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SkiPassTicketValidations_TicketId_ValidatedDate",
                table: "SkiPassTicketValidations",
                columns: new[] { "TicketId", "ValidatedDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SkiPassTicketValidations_ValidatedByUserId",
                table: "SkiPassTicketValidations",
                column: "ValidatedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SkiPassTicketValidations");
        }
    }
}
