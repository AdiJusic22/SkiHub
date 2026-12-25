using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SkiHub.Api.Data;

namespace SkiHub.Api.Catalog;

public sealed class ProductSearch
{
    [MaxLength(100)] public string? Search { get; set; }
    [Range(1, int.MaxValue)] public int? CategoryId { get; set; }
    [Range(1, int.MaxValue)] public int? BrandId { get; set; }
    [Range(1, int.MaxValue)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 20;
}

public sealed class ProductRequest
{
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    [Range(1, int.MaxValue)] public int CategoryId { get; set; }
    [Range(1, int.MaxValue)] public int BrandId { get; set; }
    public Dictionary<string, string> Specifications { get; set; } = [];
}

public sealed record ProductResponse(int Id, string Name, int CategoryId, string Category, int BrandId, string Brand, decimal? MinPrice, int TotalStock, bool HasPhoto, Dictionary<string, string> Specifications);
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
public sealed class LookupResponse { public int Id { get; init; } public string Name { get; init; } = ""; }
public sealed class LookupRequest
{
    [Required, MaxLength(120)] public string Name { get; set; } = "";
    [Range(1, int.MaxValue)] public int? CategoryId { get; set; }
}

public sealed class CatalogService(SkiHubDbContext db)
{
    private static string SerializeSpecs(Dictionary<string, string>? specs) => JsonSerializer.Serialize((specs ?? []).Where(x => !string.IsNullOrWhiteSpace(x.Value)).ToDictionary(x => x.Key, x => x.Value.Trim()));

    public async Task<PagedResponse<ProductResponse>> SearchAsync(ProductSearch request)
    {
        var query = db.Products.AsNoTracking().AsQueryable();
        var search = request.Search?.Trim();
        if (!string.IsNullOrEmpty(search)) query = query.Where(p => p.Name.Contains(search));
        if (request.CategoryId.HasValue) query = query.Where(p => p.CategoryId == request.CategoryId);
        if (request.BrandId.HasValue) query = query.Where(p => p.BrandId == request.BrandId);
        var count = await query.CountAsync();
        var skip = (long)(request.Page - 1) * request.PageSize;
        var items = skip >= count ? [] : await query.OrderBy(p => p.Name).ThenBy(p => p.Id)
            .Skip((int)skip).Take(request.PageSize)
            .Select(p => new ProductResponse(p.Id, p.Name, p.CategoryId, p.Category.Name, p.BrandId, p.Brand.Name,
                db.ProductVariants.Where(v => v.ProductId == p.Id).Min(v => (decimal?)v.SalePrice),
                db.ProductVariants.Where(v => v.ProductId == p.Id).Sum(v => (int?)v.SaleStock) ?? 0,
                db.ProductPhotos.Any(photo => photo.ProductId == p.Id), JsonSerializer.Deserialize<Dictionary<string, string>>(p.SpecificationsJson, (System.Text.Json.JsonSerializerOptions?)null) ?? new()))
            .ToListAsync();
        return new(items, request.Page, request.PageSize, count);
    }

    public Task<ProductResponse?> GetAsync(int id) => db.Products.AsNoTracking()
        .Where(p => p.Id == id)
        .Select(p => new ProductResponse(p.Id, p.Name, p.CategoryId, p.Category.Name, p.BrandId, p.Brand.Name,
            db.ProductVariants.Where(v => v.ProductId == p.Id).Min(v => (decimal?)v.SalePrice),
            db.ProductVariants.Where(v => v.ProductId == p.Id).Sum(v => (int?)v.SaleStock) ?? 0,
            db.ProductPhotos.Any(photo => photo.ProductId == p.Id), JsonSerializer.Deserialize<Dictionary<string, string>>(p.SpecificationsJson, (System.Text.Json.JsonSerializerOptions?)null) ?? new()))
        .SingleOrDefaultAsync();

    public async Task<(int? Id, string? Error)> CreateAsync(ProductRequest request)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId))
            return (null, "Odabrana kategorija ne postoji.");
        if (!await db.Brands.AnyAsync(b => b.Id == request.BrandId))
            return (null, "Odabrani brend ne postoji.");
        if (!await db.CategoryBrands.AnyAsync(x => x.CategoryId == request.CategoryId && x.BrandId == request.BrandId))
            return (null, "Odaberite brend koji pripada odabranoj kategoriji.");
        var product = new Product { Name = request.Name.Trim(), CategoryId = request.CategoryId, BrandId = request.BrandId, SpecificationsJson = SerializeSpecs(request.Specifications) };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return (product.Id, null);
    }

    public async Task<(bool Found, string? Error)> UpdateAsync(int id, ProductRequest request)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null) return (false, null);
        if (!await db.Categories.AnyAsync(x => x.Id == request.CategoryId)) return (true, "Odabrana kategorija ne postoji.");
        if (!await db.Brands.AnyAsync(x => x.Id == request.BrandId)) return (true, "Odabrani brend ne postoji.");
        if (!await db.CategoryBrands.AnyAsync(x => x.CategoryId == request.CategoryId && x.BrandId == request.BrandId))
            return (true, "Odaberite brend koji pripada odabranoj kategoriji.");
        product.Name = request.Name.Trim();
        product.CategoryId = request.CategoryId;
        product.BrandId = request.BrandId;
        product.SpecificationsJson = SerializeSpecs(request.Specifications);
        await db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<PagedResponse<LookupResponse>> LookupsAsync(bool categories, int? categoryId, string? search, int page, int pageSize)
    {
        IQueryable<LookupResponse> query = categories
            ? db.Categories.AsNoTracking().Select(x => new LookupResponse { Id = x.Id, Name = x.Name })
            : categoryId.HasValue
                ? db.CategoryBrands.AsNoTracking().Where(x => x.CategoryId == categoryId.Value)
                    .Select(x => new LookupResponse { Id = x.BrandId, Name = x.Brand.Name })
                : db.Brands.AsNoTracking().Select(x => new LookupResponse { Id = x.Id, Name = x.Name });
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Name.Contains(search.Trim()));
        var count = await query.CountAsync();
        var skip = (long)(page - 1) * pageSize;
        var items = skip >= count ? [] : await query.OrderBy(c => c.Name).ThenBy(c => c.Id)
            .Skip((int)skip).Take(pageSize).ToListAsync();
        return new(items, page, pageSize, count);
    }

    public async Task<int> CreateLookupAsync(bool categories, string name)
    {
        if (categories) { var item = new Category { Name = name.Trim() }; db.Categories.Add(item); await db.SaveChangesAsync(); return item.Id; }
        var brand = new Brand { Name = name.Trim() }; db.Brands.Add(brand); await db.SaveChangesAsync(); return brand.Id;
    }

    public async Task<(int? Id, string? Error)> CreateBrandForCategoryAsync(string name, int categoryId)
    {
        name = name.Trim();
        if (string.IsNullOrWhiteSpace(name)) return (null, "Unesite naziv brenda.");
        if (!await db.Categories.AnyAsync(x => x.Id == categoryId)) return (null, "Odabrana kategorija ne postoji.");
        var brand = await db.Brands.OrderBy(x => x.Id).FirstOrDefaultAsync(x => x.Name == name);
        if (brand is null)
        {
            brand = new Brand { Name = name };
            db.Brands.Add(brand);
            await db.SaveChangesAsync();
        }
        if (!await db.CategoryBrands.AnyAsync(x => x.CategoryId == categoryId && x.BrandId == brand.Id))
        {
            db.CategoryBrands.Add(new CategoryBrand { CategoryId = categoryId, BrandId = brand.Id });
            await db.SaveChangesAsync();
        }
        return (brand.Id, null);
    }

    public async Task<bool> UpdateLookupAsync(bool categories, int id, string name)
    {
        if (categories) { var item = await db.Categories.FindAsync(id); if (item is null) return false; item.Name = name.Trim(); }
        else { var item = await db.Brands.FindAsync(id); if (item is null) return false; item.Name = name.Trim(); }
        await db.SaveChangesAsync(); return true;
    }

    public async Task<(bool Found, bool InUse)> DeleteLookupAsync(bool categories, int id)
    {
        if (categories)
        {
            var item = await db.Categories.FindAsync(id); if (item is null) return (false, false);
            if (await db.Products.AnyAsync(x => x.CategoryId == id)) return (true, true);
            db.Categories.Remove(item);
        }
        else
        {
            var item = await db.Brands.FindAsync(id); if (item is null) return (false, false);
            if (await db.Products.AnyAsync(x => x.BrandId == id)) return (true, true);
            db.Brands.Remove(item);
        }
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 547 })
        { return (true, true); }
        return (true, false);
    }
}
