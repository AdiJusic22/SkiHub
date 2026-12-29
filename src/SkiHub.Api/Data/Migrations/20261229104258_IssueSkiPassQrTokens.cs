using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkiHub.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class IssueSkiPassQrTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SkiPassTickets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReservationId = table.Column<int>(type: "int", nullable: false),
                    TicketNumber = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    IssuedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RedeemedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RedeemedByUserId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SkiPassTickets", x => x.Id);
                    table.CheckConstraint("CK_SkiPassTicket_Number", "[TicketNumber] > 0");
                    table.ForeignKey(
                        name: "FK_SkiPassTickets_SkiPassReservations_ReservationId",
                        column: x => x.ReservationId,
                        principalTable: "SkiPassReservations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SkiPassTickets_Users_RedeemedByUserId",
                        column: x => x.RedeemedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SkiPassTickets_RedeemedByUserId",
                table: "SkiPassTickets",
                column: "RedeemedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SkiPassTickets_ReservationId_TicketNumber",
                table: "SkiPassTickets",
                columns: new[] { "ReservationId", "TicketNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SkiPassTickets_TokenHash",
                table: "SkiPassTickets",
                column: "TokenHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SkiPassTickets");
        }
    }
}
