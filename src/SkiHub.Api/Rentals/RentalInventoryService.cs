using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SkiHub.Api.Catalog;
using SkiHub.Api.Data;

namespace SkiHub.Api.Rentals;

public sealed record RentalShopResponse(int Id, string Name, int ResortId, string Resort);
public sealed record RentalUnitResponse(int Id, int VariantId, string Product, string Sku, string Size, decimal DailyRate, int ShopId, string Shop, string InventoryCode, EquipmentStatus Status);
public sealed record RentalVariantOption(int Id, string Product, string Sku, string Size, decimal DailyRate);
public sealed record CreateRentalShopRequest(string ResortName, string ShopName);
public sealed record CreateRentalUnitRequest(int VariantId, int ShopId, string InventoryCode);

public sealed class RentalInventoryService(SkiHubDbContext db)
{
    public async Task<PagedResponse<RentalVariantOption>> VariantsAsync(int page, int pageSize, string? search)
    {
        var query = db.ProductVariants.AsNoTracking().Where(x => x.RentalDailyRate > 0);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var value = search.Trim();
            query = query.Where(x => x.Product.Name.Contains(value) || x.Sku.Contains(value) || (x.Size != null && x.Size.Name.Contains(value)));
        }
        var count = await query.CountAsync();
        var skip = (long)(page - 1) * pageSize;
        var rows = skip >= count ? [] : await query.Include(x => x.Product).Include(x => x.Size)
            .OrderBy(x => x.Product.Name).ThenBy(x => x.Sku).Skip((int)skip).Take(pageSize).ToListAsync();
        return new(rows.Select(x => new RentalVariantOption(x.Id, x.Product.Name, x.Sku, x.Size?.Name ?? "Nije određena", x.RentalDailyRate)).ToArray(), page, pageSize, count);
    }

    public async Task<IReadOnlyList<RentalShopResponse>> ShopsAsync() => await db.Shops.AsNoTracking()
        .OrderBy(x => x.SkiResort.Name).ThenBy(x => x.Name)
        .Select(x => new RentalShopResponse(x.Id, x.Name, x.SkiResortId, x.SkiResort.Name)).ToArrayAsync();

    public async Task<(RentalShopResponse? Shop, string? Error)> CreateShopAsync(CreateRentalShopRequest request)
    {
        var resortName = request.ResortName.Trim();
        var shopName = request.ShopName.Trim();
        if (string.IsNullOrWhiteSpace(resortName) || string.IsNullOrWhiteSpace(shopName)) return (null, "Unesite naziv skijališta i poslovnice.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var resort = await db.SkiResorts.SingleOrDefaultAsync(x => x.Name == resortName);
        if (resort is null)
        {
            resort = new SkiResort { Name = resortName };
            db.SkiResorts.Add(resort);
            await db.SaveChangesAsync();
        }
        if (await db.Shops.AnyAsync(x => x.SkiResortId == resort.Id && x.Name == shopName)) return (null, "Ta poslovnica već postoji u odabranom skijalištu.");
        var shop = new Shop { Name = shopName, SkiResortId = resort.Id };
        db.Shops.Add(shop);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return (new(shop.Id, shop.Name, resort.Id, resort.Name), null);
    }

    public async Task<PagedResponse<RentalUnitResponse>> UnitsAsync(int page, int pageSize, int? shopId, string? search)
    {
        var query = db.EquipmentUnits.AsNoTracking().AsQueryable();
        if (shopId.HasValue) query = query.Where(x => x.ShopId == shopId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var value = search.Trim();
            query = query.Where(x => x.InventoryCode.Contains(value) || x.ProductVariant.Sku.Contains(value) || x.ProductVariant.Product.Name.Contains(value));
        }
        var count = await query.CountAsync();
        var skip = (long)(page - 1) * pageSize;
        var rows = skip >= count ? [] : await query.Include(x => x.ProductVariant).ThenInclude(x => x.Product)
            .Include(x => x.ProductVariant).ThenInclude(x => x.Size).Include(x => x.Shop)
            .OrderBy(x => x.InventoryCode).Skip((int)skip).Take(pageSize).ToListAsync();
        return new(rows.Select(x => new RentalUnitResponse(x.Id, x.ProductVariantId, x.ProductVariant.Product.Name,
            x.ProductVariant.Sku, x.ProductVariant.Size?.Name ?? "Nije određena", x.ProductVariant.RentalDailyRate,
            x.ShopId, x.Shop.Name, x.InventoryCode, x.Status)).ToArray(), page, pageSize, count);
    }

    public async Task<(RentalUnitResponse? Unit, string? Error)> CreateUnitAsync(CreateRentalUnitRequest request)
    {
        var code = request.InventoryCode.Trim();
        if (string.IsNullOrWhiteSpace(code) || code.Length > 80) return (null, "Inventarski kod je obavezan i može imati najviše 80 znakova.");
        var variant = await db.ProductVariants.Include(x => x.Product).Include(x => x.Size).SingleOrDefaultAsync(x => x.Id == request.VariantId);
        var shop = await db.Shops.SingleOrDefaultAsync(x => x.Id == request.ShopId);
        if (variant is null || shop is null) return (null, "Varijanta ili poslovnica nisu pronađeni.");
        if (variant.RentalDailyRate <= 0) return (null, "Prvo postavite cijenu najma po danu na varijanti proizvoda.");
        var unit = new EquipmentUnit { ProductVariantId = variant.Id, ShopId = shop.Id, InventoryCode = code, Status = EquipmentStatus.Available };
        db.EquipmentUnits.Add(unit);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        { return (null, "Inventarski kod već postoji."); }
        return (new(unit.Id, variant.Id, variant.Product.Name, variant.Sku, variant.Size?.Name ?? "Nije određena",
            variant.RentalDailyRate, shop.Id, shop.Name, unit.InventoryCode, unit.Status), null);
    }

    public async Task<(bool Found, string? Error)> SetUnitStatusAsync(int id, EquipmentStatus status)
    {
        var unit = await db.EquipmentUnits.SingleOrDefaultAsync(x => x.Id == id);
        if (unit is null) return (false, null);
        if (!Enum.IsDefined(status)) return (true, "Nepoznato stanje opreme.");
        unit.Status = status;
        await db.SaveChangesAsync();
        return (true, null);
    }
}
