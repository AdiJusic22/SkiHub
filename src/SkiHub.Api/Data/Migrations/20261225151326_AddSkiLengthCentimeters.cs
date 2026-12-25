using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkiHub.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSkiLengthCentimeters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LengthCm",
                table: "ProductVariants",
                type: "int",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductVariant_SkiLength",
                table: "ProductVariants",
                sql: "[LengthCm] IS NULL OR ([LengthCm] >= 50 AND [LengthCm] <= 250)");

            // Ski variants use length in centimeters instead of apparel/shoe sizes.
            migrationBuilder.Sql("UPDATE pv SET SizeId = NULL FROM ProductVariants pv INNER JOIN Products p ON p.Id = pv.ProductId WHERE p.CategoryId = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ProductVariant_SkiLength",
                table: "ProductVariants");

            migrationBuilder.DropColumn(
                name: "LengthCm",
                table: "ProductVariants");
        }
    }
}
