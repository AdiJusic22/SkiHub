using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SkiHub.Api.Data;

namespace SkiHub.Api.Catalog;

public sealed class VariantRequest
{
    [Required, MaxLength(80)] public string Sku { get; set; } = "";
    [Range(1, int.MaxValue)] public int? SizeId { get; set; }
    [MaxLength(120)] public string? SizeLabel { get; set; }
    [Range(50, 250)] public int? LengthCm { get; set; }
    [Required, Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? SalePrice { get; set; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal RentalDailyRate { get; set; }
    [Required, Range(0, int.MaxValue)] public int? SaleStock { get; set; }
}
public sealed record VariantResponse(int Id, int ProductId, string Sku, int? SizeId, string? Size, string? SizeLabel, int? LengthCm, decimal SalePrice, decimal RentalDailyRate, int SaleStock);

public sealed class VariantService(SkiHubDbContext db)
{
    public async Task<PagedResponse<VariantResponse>?> ListAsync(int productId, string? search, int page, int pageSize)
    {
        if (!await db.Products.AnyAsync(x => x.Id == productId)) return null;
        var query = db.ProductVariants.AsNoTracking().Where(x => x.ProductId == productId);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Sku.Contains(search.Trim()) || (x.Size != null && (x.Size.Name.Contains(search.Trim()) || (x.SizeLabel != null && x.SizeLabel.Contains(search.Trim())))) || (x.LengthCm.HasValue && x.LengthCm.Value.ToString().Contains(search.Trim())));
        var count = await query.CountAsync();
        var skip = (long)(page - 1) * pageSize;
        var items = skip >= count ? [] : await query.OrderBy(x => x.Sku).ThenBy(x => x.Id)
            .Skip((int)skip).Take(pageSize)
            .Select(x => new VariantResponse(x.Id, x.ProductId, x.Sku, x.SizeId, x.Size == null ? null : x.Size.Name, x.SizeLabel, x.LengthCm, x.SalePrice, x.RentalDailyRate, x.SaleStock)).ToListAsync();
        return new(items, page, pageSize, count);
    }

    public async Task<(bool Found, int? Id, string? Error)> SaveAsync(int productId, int? variantId, VariantRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Sku)) return (true, null, "Unesite SKU.");
        if (request.SalePrice != decimal.Round(request.SalePrice!.Value, 2)) return (true, null, "Cijena može imati najviše dvije decimale.");
        if (!await db.Products.AnyAsync(x => x.Id == productId)) return (false, null, null);
        var product = await db.Products.SingleAsync(x => x.Id == productId);
        if (product.CategoryId == CategoryIds.Skis)
        {
            if (request.SizeId.HasValue) return (true, null, "Skije koriste dužinu u centimetrima, ne konfekcijsku veličinu.");
            if (!request.LengthCm.HasValue) return (true, null, "Unesite dužinu skije u centimetrima.");
        }
        else
        {
            if (request.LengthCm.HasValue) return (true, null, "Dužina u centimetrima namijenjena je skijama.");
            if (!request.SizeId.HasValue || !await db.EquipmentSizes.AnyAsync(x => x.Id == request.SizeId)) return (true, null, "Odaberite postojeću veličinu.");
        }
        var sku = request.Sku.Trim();
        if (await db.ProductVariants.AnyAsync(x => x.Sku == sku && x.Id != variantId)) return (true, null, "SKU već postoji.");
        ProductVariant variant;
        if (variantId.HasValue)
        {
            var existing = await db.ProductVariants.SingleOrDefaultAsync(x => x.Id == variantId && x.ProductId == productId);
            if (existing is null) return (false, null, null);
            variant = existing;
        }
        else
        {
            variant = new ProductVariant { ProductId = productId, Sku = sku };
            db.ProductVariants.Add(variant);
        }
        variant.Sku = sku; variant.SizeId = request.SizeId; variant.SizeLabel = string.IsNullOrWhiteSpace(request.SizeLabel) ? null : request.SizeLabel.Trim(); variant.LengthCm = request.LengthCm;
        variant.SalePrice = request.SalePrice.Value; variant.RentalDailyRate = request.RentalDailyRate; variant.SaleStock = request.SaleStock!.Value;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        { return (true, null, "SKU već postoji."); }
        return (true, variant.Id, null);
    }

    public async Task<PagedResponse<LookupResponse>> SizesAsync(string? search, int page, int pageSize)
    {
        var query = db.EquipmentSizes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Name.Contains(search.Trim()));
        var count = await query.CountAsync();
        var skip = (long)(page - 1) * pageSize;
        var items = skip >= count ? [] : await query.OrderBy(x => x.Name).ThenBy(x => x.Id).Skip((int)skip).Take(pageSize)
            .Select(x => new LookupResponse { Id = x.Id, Name = x.Name }).ToListAsync();
        return new(items, page, pageSize, count);
    }

    public async Task<(bool Found, int? Id, string? Error)> SaveSizeAsync(int? id, string name)
    {
        name = name.Trim();
        if (string.IsNullOrWhiteSpace(name)) return (true, null, "Unesite veličinu.");
        if (await db.EquipmentSizes.AnyAsync(x => x.Name == name && x.Id != id)) return (true, null, "Veličina već postoji.");
        EquipmentSize size;
        if (id.HasValue) { var existing = await db.EquipmentSizes.FindAsync(id.Value); if (existing is null) return (false, null, null); size = existing; size.Name = name; }
        else { size = new EquipmentSize { Name = name }; db.EquipmentSizes.Add(size); }
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 }) { return (true, null, "Veličina već postoji."); }
        return (true, size.Id, null);
    }

    public async Task<(bool Found, bool InUse)> DeleteSizeAsync(int id)
    {
        var size = await db.EquipmentSizes.FindAsync(id);
        if (size is null) return (false, false);
        if (await db.ProductVariants.AnyAsync(x => x.SizeId == id)) return (true, true);
        db.EquipmentSizes.Remove(size);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 }) { return (true, true); }
        return (true, false);
    }
}
