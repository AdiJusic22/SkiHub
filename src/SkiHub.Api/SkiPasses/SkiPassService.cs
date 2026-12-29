using Microsoft.EntityFrameworkCore;
using SkiHub.Api.Data;

namespace SkiHub.Api.SkiPasses;

public sealed record SkiPassResortResponse(int Id, string Name);
public sealed record SkiPassTypeResponse(int Id, int ResortId, string Resort, string Name, int DurationDays, decimal Price, bool IsChild, bool IsActive);
public sealed record SaveSkiPassTypeRequest(int ResortId, string Name, int DurationDays, decimal Price, bool IsChild, bool IsActive);

public sealed class SkiPassService(SkiHubDbContext db)
{
    public async Task<IReadOnlyList<SkiPassResortResponse>> ResortsAsync() => await db.SkiResorts.AsNoTracking()
        .OrderBy(x => x.Name).Select(x => new SkiPassResortResponse(x.Id, x.Name)).ToArrayAsync();

    public async Task<IReadOnlyList<SkiPassTypeResponse>> TypesAsync(bool activeOnly = false)
    {
        var query = db.SkiPassTypes.AsNoTracking().AsQueryable();
        if (activeOnly) query = query.Where(x => x.IsActive);
        return await query.Include(x => x.SkiResort).OrderBy(x => x.SkiResort.Name).ThenBy(x => x.Name)
        .Select(x => new SkiPassTypeResponse(x.Id, x.SkiResortId, x.SkiResort.Name, x.Name, x.DurationDays, x.Price, x.IsChild, x.IsActive))
        .ToArrayAsync();
    }

    public async Task<SkiPassTypeResponse?> TypeAsync(int id, bool activeOnly = false) => await db.SkiPassTypes.AsNoTracking()
        .Where(x => x.Id == id && (!activeOnly || x.IsActive))
        .Select(x => new SkiPassTypeResponse(x.Id, x.SkiResortId, x.SkiResort.Name, x.Name, x.DurationDays, x.Price, x.IsChild, x.IsActive))
        .SingleOrDefaultAsync();

    public async Task<(bool Found, int? TypeId, string? Error)> SaveTypeAsync(int? id, SaveSkiPassTypeRequest request)
    {
        var name = request.Name?.Trim() ?? "";
        if (request.ResortId <= 0 || !await db.SkiResorts.AnyAsync(x => x.Id == request.ResortId))
            return (true, null, "Odaberite postojeće skijalište.");
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120)
            return (true, null, "Naziv karte je obavezan i može imati najviše 120 znakova.");
        if (request.DurationDays is < 1 or > 14)
            return (true, null, "Trajanje karte mora biti između 1 i 14 dana.");
        if (request.Price < 0 || request.Price > 9999999999999999.99m || decimal.Round(request.Price, 2) != request.Price)
            return (true, null, "Cijena mora biti nenegativna i imati najviše dvije decimale.");
        if (await db.SkiPassTypes.AnyAsync(x => x.SkiResortId == request.ResortId && x.Name == name && x.Id != id))
            return (true, null, "Ta vrsta karte već postoji za odabrano skijalište.");

        SkiPassType type;
        if (id.HasValue)
        {
            var existing = await db.SkiPassTypes.SingleOrDefaultAsync(x => x.Id == id.Value);
            if (existing is null) return (false, null, null);
            type = existing;
        }
        else
        {
            type = new SkiPassType { Name = name };
            db.SkiPassTypes.Add(type);
        }
        type.SkiResortId = request.ResortId;
        type.Name = name;
        type.DurationDays = request.DurationDays;
        type.Price = request.Price;
        type.IsChild = request.IsChild;
        type.IsActive = request.IsActive;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { return (true, null, "Vrstu karte nije moguće sačuvati; provjerite naziv i skijalište."); }
        return (true, type.Id, null);
    }
}
