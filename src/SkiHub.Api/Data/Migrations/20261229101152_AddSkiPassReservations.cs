using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkiHub.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSkiPassReservations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SkiPassReservations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    SkiPassTypeId = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SkiPassReservations", x => x.Id);
                    table.CheckConstraint("CK_SkiPassReservation_Dates", "[EndDate] >= [StartDate]");
                    table.CheckConstraint("CK_SkiPassReservation_Quantity", "[Quantity] > 0");
                    table.CheckConstraint("CK_SkiPassReservation_UnitPrice", "[UnitPrice] >= 0");
                    table.ForeignKey(
                        name: "FK_SkiPassReservations_SkiPassTypes_SkiPassTypeId",
                        column: x => x.SkiPassTypeId,
                        principalTable: "SkiPassTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SkiPassReservations_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SkiPassReservations_SkiPassTypeId_StartDate_Status",
                table: "SkiPassReservations",
                columns: new[] { "SkiPassTypeId", "StartDate", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_SkiPassReservations_UserId",
                table: "SkiPassReservations",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SkiPassReservations");
        }
    }
}
