using System.ComponentModel.DataAnnotations;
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
}

public sealed record ProductResponse(int Id, string Name, int CategoryId, string Category, int BrandId, string Brand);
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
public sealed record LookupResponse(int Id, string Name);

public sealed class CatalogService(SkiHubDbContext db)
{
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
            .Select(p => new ProductResponse(p.Id, p.Name, p.CategoryId, p.Category.Name, p.BrandId, p.Brand.Name))
            .ToListAsync();
        return new(items, request.Page, request.PageSize, count);
    }

    public Task<ProductResponse?> GetAsync(int id) => db.Products.AsNoTracking()
        .Where(p => p.Id == id)
        .Select(p => new ProductResponse(p.Id, p.Name, p.CategoryId, p.Category.Name, p.BrandId, p.Brand.Name))
        .SingleOrDefaultAsync();

    public async Task<(int? Id, string? Error)> CreateAsync(ProductRequest request)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId))
            return (null, "Odabrana kategorija ne postoji.");
        if (!await db.Brands.AnyAsync(b => b.Id == request.BrandId))
            return (null, "Odabrani brend ne postoji.");
        var product = new Product { Name = request.Name.Trim(), CategoryId = request.CategoryId, BrandId = request.BrandId };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return (product.Id, null);
    }

    public async Task<PagedResponse<LookupResponse>> CategoriesAsync(int page, int pageSize)
    {
        var query = db.Categories.AsNoTracking();
        var count = await query.CountAsync();
        var skip = (long)(page - 1) * pageSize;
        var items = skip >= count ? [] : await query.OrderBy(c => c.Name).ThenBy(c => c.Id)
            .Skip((int)skip).Take(pageSize).Select(c => new LookupResponse(c.Id, c.Name)).ToListAsync();
        return new(items, page, pageSize, count);
    }
}
