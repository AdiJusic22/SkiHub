using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkiHub.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRentalReturnAndUnitAllocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "IssuedAtUtc",
                table: "RentalReservations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IssuedByUserId",
                table: "RentalReservations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LateFee",
                table: "RentalReservations",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "ReturnCondition",
                table: "RentalReservations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReturnNotes",
                table: "RentalReservations",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReturnedAtUtc",
                table: "RentalReservations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReturnedByUserId",
                table: "RentalReservations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StatusChangedAtUtc",
                table: "EquipmentUnits",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StatusChangedByUserId",
                table: "EquipmentUnits",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StatusNote",
                table: "EquipmentUnits",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RentalReservationUnits",
                columns: table => new
                {
                    RentalReservationId = table.Column<int>(type: "int", nullable: false),
                    EquipmentUnitId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RentalReservationUnits", x => new { x.RentalReservationId, x.EquipmentUnitId });
                    table.ForeignKey(
                        name: "FK_RentalReservationUnits_EquipmentUnits_EquipmentUnitId",
                        column: x => x.EquipmentUnitId,
                        principalTable: "EquipmentUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RentalReservationUnits_RentalReservations_RentalReservationId",
                        column: x => x.RentalReservationId,
                        principalTable: "RentalReservations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RentalReservations_IssuedByUserId",
                table: "RentalReservations",
                column: "IssuedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RentalReservations_ReturnedByUserId",
                table: "RentalReservations",
                column: "ReturnedByUserId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RentalReservation_LateFee",
                table: "RentalReservations",
                sql: "[LateFee] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentUnits_StatusChangedByUserId",
                table: "EquipmentUnits",
                column: "StatusChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RentalReservationUnits_EquipmentUnitId",
                table: "RentalReservationUnits",
                column: "EquipmentUnitId");

            migrationBuilder.AddForeignKey(
                name: "FK_EquipmentUnits_Users_StatusChangedByUserId",
                table: "EquipmentUnits",
                column: "StatusChangedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RentalReservations_Users_IssuedByUserId",
                table: "RentalReservations",
                column: "IssuedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RentalReservations_Users_ReturnedByUserId",
                table: "RentalReservations",
                column: "ReturnedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EquipmentUnits_Users_StatusChangedByUserId",
                table: "EquipmentUnits");

            migrationBuilder.DropForeignKey(
                name: "FK_RentalReservations_Users_IssuedByUserId",
                table: "RentalReservations");

            migrationBuilder.DropForeignKey(
                name: "FK_RentalReservations_Users_ReturnedByUserId",
                table: "RentalReservations");

            migrationBuilder.DropTable(
                name: "RentalReservationUnits");

            migrationBuilder.DropIndex(
                name: "IX_RentalReservations_IssuedByUserId",
                table: "RentalReservations");

            migrationBuilder.DropIndex(
                name: "IX_RentalReservations_ReturnedByUserId",
                table: "RentalReservations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RentalReservation_LateFee",
                table: "RentalReservations");

            migrationBuilder.DropIndex(
                name: "IX_EquipmentUnits_StatusChangedByUserId",
                table: "EquipmentUnits");

            migrationBuilder.DropColumn(
                name: "IssuedAtUtc",
                table: "RentalReservations");

            migrationBuilder.DropColumn(
                name: "IssuedByUserId",
                table: "RentalReservations");

            migrationBuilder.DropColumn(
                name: "LateFee",
                table: "RentalReservations");

            migrationBuilder.DropColumn(
                name: "ReturnCondition",
                table: "RentalReservations");

            migrationBuilder.DropColumn(
                name: "ReturnNotes",
                table: "RentalReservations");

            migrationBuilder.DropColumn(
                name: "ReturnedAtUtc",
                table: "RentalReservations");

            migrationBuilder.DropColumn(
                name: "ReturnedByUserId",
                table: "RentalReservations");

            migrationBuilder.DropColumn(
                name: "StatusChangedAtUtc",
                table: "EquipmentUnits");

            migrationBuilder.DropColumn(
                name: "StatusChangedByUserId",
                table: "EquipmentUnits");

            migrationBuilder.DropColumn(
                name: "StatusNote",
                table: "EquipmentUnits");
        }
    }
}
