using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkiHub.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRentalDailyRate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ProductVariant_Price",
                table: "ProductVariants");

            migrationBuilder.AddColumn<decimal>(
                name: "RentalDailyRate",
                table: "ProductVariants",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductVariant_Price",
                table: "ProductVariants",
                sql: "[SalePrice] >= 0 AND [RentalDailyRate] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ProductVariant_Price",
                table: "ProductVariants");

            migrationBuilder.DropColumn(
                name: "RentalDailyRate",
                table: "ProductVariants");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductVariant_Price",
                table: "ProductVariants",
                sql: "[SalePrice] >= 0");
        }
    }
}
