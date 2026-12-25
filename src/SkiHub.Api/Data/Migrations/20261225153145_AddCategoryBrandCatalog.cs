using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkiHub.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCategoryBrandCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CategoryBrands",
                columns: table => new
                {
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    BrandId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoryBrands", x => new { x.CategoryId, x.BrandId });
                    table.ForeignKey(
                        name: "FK_CategoryBrands_Brands_BrandId",
                        column: x => x.BrandId,
                        principalTable: "Brands",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CategoryBrands_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CategoryBrands_BrandId",
                table: "CategoryBrands",
                column: "BrandId");

            migrationBuilder.Sql("""
                DECLARE @CategoryBrands TABLE (CategoryName nvarchar(120), BrandName nvarchar(120));
                INSERT INTO @CategoryBrands (CategoryName, BrandName) VALUES
                (N'Brile',N'Oakley'),(N'Brile',N'Smith'),(N'Brile',N'Uvex'),(N'Brile',N'Salomon'),(N'Brile',N'Atomic'),(N'Brile',N'Head'),(N'Brile',N'Bollé'),(N'Brile',N'Scott'),(N'Brile',N'Julbo'),(N'Brile',N'Giro'),(N'Brile',N'POC'),(N'Brile',N'Dragon'),
                (N'Kacige',N'Atomic'),(N'Kacige',N'POC'),(N'Kacige',N'Smith'),(N'Kacige',N'Uvex'),(N'Kacige',N'Giro'),(N'Kacige',N'Salomon'),(N'Kacige',N'Head'),(N'Kacige',N'Rossignol'),(N'Kacige',N'Bollé'),(N'Kacige',N'Alpina'),(N'Kacige',N'Scott'),(N'Kacige',N'Sweet Protection'),
                (N'Pancerice',N'Atomic'),(N'Pancerice',N'Salomon'),(N'Pancerice',N'Head'),(N'Pancerice',N'Rossignol'),(N'Pancerice',N'Fischer'),(N'Pancerice',N'Nordica'),(N'Pancerice',N'Tecnica'),(N'Pancerice',N'Lange'),(N'Pancerice',N'Dalbello'),
                (N'Rukavice',N'Reusch'),(N'Rukavice',N'Level'),(N'Rukavice',N'Hestra'),(N'Rukavice',N'Leki'),(N'Rukavice',N'Ziener'),(N'Rukavice',N'Rossignol'),(N'Rukavice',N'Salomon'),(N'Rukavice',N'Atomic'),(N'Rukavice',N'Dakine'),(N'Rukavice',N'Scott'),(N'Rukavice',N'Black Diamond'),(N'Rukavice',N'Burton'),
                (N'Skije',N'Atomic'),(N'Skije',N'Rossignol'),(N'Skije',N'Head'),(N'Skije',N'Salomon'),(N'Skije',N'Fischer'),(N'Skije',N'Nordica'),(N'Skije',N'Blizzard'),(N'Skije',N'Völkl'),(N'Skije',N'Elan'),
                (N'Štapovi',N'Leki'),(N'Štapovi',N'Komperdell'),(N'Štapovi',N'Swix'),(N'Štapovi',N'Atomic'),(N'Štapovi',N'Rossignol'),(N'Štapovi',N'Salomon'),(N'Štapovi',N'Fischer'),(N'Štapovi',N'Head'),(N'Štapovi',N'Scott');

                INSERT INTO Brands (Name)
                SELECT DISTINCT seed.BrandName
                FROM @CategoryBrands seed
                WHERE NOT EXISTS (SELECT 1 FROM Brands existing WHERE existing.Name = seed.BrandName);

                INSERT INTO CategoryBrands (CategoryId, BrandId)
                SELECT DISTINCT category.Id, brand.Id
                FROM @CategoryBrands seed
                INNER JOIN Categories category ON category.Name = seed.CategoryName
                INNER JOIN Brands brand ON brand.Name = seed.BrandName
                WHERE NOT EXISTS (
                    SELECT 1 FROM CategoryBrands existing
                    WHERE existing.CategoryId = category.Id AND existing.BrandId = brand.Id);

                INSERT INTO CategoryBrands (CategoryId, BrandId)
                SELECT DISTINCT product.CategoryId, product.BrandId
                FROM Products product
                WHERE NOT EXISTS (
                    SELECT 1 FROM CategoryBrands existing
                    WHERE existing.CategoryId = product.CategoryId AND existing.BrandId = product.BrandId);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CategoryBrands");
        }
    }
}
