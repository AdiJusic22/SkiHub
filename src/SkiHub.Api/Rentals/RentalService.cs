using System.Data;
using Microsoft.EntityFrameworkCore;
using SkiHub.Api.Catalog;
using SkiHub.Api.Data;

namespace SkiHub.Api.Rentals;

public sealed record RentalEquipmentResponse(int VariantId, string Product, string Sku, string Size, decimal DailyRate, int AvailableUnits, int ShopId, string Shop);
public sealed record RentalReservationResponse(int Id, int UserId, string Customer, int VariantId, string Product, string Sku, string Size, int ShopId, string Shop, DateOnly StartDate, DateOnly EndDate, int Quantity, decimal DailyRate, RentalStatus Status, DateTime CreatedAtUtc);
public sealed record CreateRentalRequest(int VariantId, int ShopId, DateOnly StartDate, DateOnly EndDate, int Quantity);

public sealed class RentalService(SkiHubDbContext db)
{
    public async Task<IReadOnlyList<RentalEquipmentResponse>> AvailableAsync(DateOnly start, DateOnly end, int? shopId)
    {
        if (end < start || end < DateOnly.FromDateTime(DateTime.UtcNow)) return [];
        var units = db.EquipmentUnits.AsNoTracking().Where(x => x.Status == EquipmentStatus.Available);
        if (shopId.HasValue) units = units.Where(x => x.ShopId == shopId.Value);
        var groups = await units.GroupBy(x => new { x.ProductVariantId, x.ShopId })
            .Select(g => new { g.Key.ProductVariantId, g.Key.ShopId, Count = g.Count() }).ToListAsync();
        var results = new List<RentalEquipmentResponse>();
        foreach (var group in groups)
        {
            var reserved = await db.RentalReservations.Where(x => x.ProductVariantId == group.ProductVariantId && x.ShopId == group.ShopId &&
                x.StartDate <= end && x.EndDate >= start && (x.Status == RentalStatus.Reserved || x.Status == RentalStatus.Issued))
                .SumAsync(x => (int?)x.Quantity) ?? 0;
            var variant = await db.ProductVariants.AsNoTracking().Include(x => x.Product).Include(x => x.Size)
                .SingleAsync(x => x.Id == group.ProductVariantId);
            var shop = await db.Shops.AsNoTracking().SingleAsync(x => x.Id == group.ShopId);
            if (group.Count - reserved > 0 && variant.RentalDailyRate > 0)
                results.Add(new(variant.Id, variant.Product.Name, variant.Sku, variant.Size?.Name ?? "Nije određena", variant.RentalDailyRate,
                    group.Count - reserved, shop.Id, shop.Name));
        }
        return results.OrderBy(x => x.Product).ThenBy(x => x.Size).ToArray();
    }

    public async Task<(RentalReservationResponse? Reservation, string? Error)> CreateAsync(int userId, CreateRentalRequest request)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.StartDate < today || request.EndDate < request.StartDate || request.EndDate.DayNumber - request.StartDate.DayNumber > 30)
            return (null, "Datumi najma nisu ispravni; najam može trajati najviše 31 dan.");
        if (request.Quantity is < 1 or > 10) return (null, "Količina mora biti između 1 i 10.");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var variant = await db.ProductVariants.Include(x => x.Product).Include(x => x.Size).SingleOrDefaultAsync(x => x.Id == request.VariantId);
        var shop = await db.Shops.SingleOrDefaultAsync(x => x.Id == request.ShopId);
        if (variant is null || shop is null) return (null, "Oprema ili poslovnica nisu pronađeni.");
        if (variant.RentalDailyRate <= 0) return (null, "Za ovu varijantu nije postavljena dnevna cijena najma.");
        var fleet = await db.EquipmentUnits.CountAsync(x => x.ProductVariantId == request.VariantId && x.ShopId == request.ShopId && x.Status == EquipmentStatus.Available);
        var reserved = await db.RentalReservations.Where(x => x.ProductVariantId == request.VariantId && x.ShopId == request.ShopId &&
            x.StartDate <= request.EndDate && x.EndDate >= request.StartDate && (x.Status == RentalStatus.Reserved || x.Status == RentalStatus.Issued))
            .SumAsync(x => (int?)x.Quantity) ?? 0;
        if (fleet - reserved < request.Quantity) return (null, "Nema dovoljno slobodnih komada opreme za odabrani period.");

        var reservation = new RentalReservation { UserId = userId, ProductVariantId = request.VariantId, ShopId = request.ShopId,
            StartDate = request.StartDate, EndDate = request.EndDate, Quantity = request.Quantity, DailyRate = variant.RentalDailyRate,
            Status = RentalStatus.Reserved, CreatedAtUtc = DateTime.UtcNow };
        db.RentalReservations.Add(reservation);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return (await GetAsync(reservation.Id), null);
    }

    public async Task<PagedResponse<RentalReservationResponse>> ListAsync(int? userId, int page, int pageSize)
    {
        var query = db.RentalReservations.AsNoTracking();
        if (userId.HasValue) query = query.Where(x => x.UserId == userId.Value);
        var count = await query.CountAsync();
        var skip = (long)(page - 1) * pageSize;
        var rows = skip >= count ? [] : await query.Include(x => x.User).Include(x => x.ProductVariant).ThenInclude(x => x.Product)
            .Include(x => x.ProductVariant).ThenInclude(x => x.Size).Include(x => x.Shop).OrderByDescending(x => x.CreatedAtUtc)
            .Skip((int)skip).Take(pageSize).ToListAsync();
        return new(rows.Select(ToResponse).ToArray(), page, pageSize, count);
    }

    public async Task<RentalReservationResponse?> GetAsync(int id)
    {
        var row = await db.RentalReservations.AsNoTracking().Include(x => x.User).Include(x => x.ProductVariant).ThenInclude(x => x.Product)
            .Include(x => x.ProductVariant).ThenInclude(x => x.Size).Include(x => x.Shop).SingleOrDefaultAsync(x => x.Id == id);
        return row is null ? null : ToResponse(row);
    }

    public async Task<(bool Found, string? Error)> SetStatusAsync(int id, RentalStatus status)
    {
        var row = await db.RentalReservations.SingleOrDefaultAsync(x => x.Id == id);
        if (row is null) return (false, null);
        var allowed = row.Status switch
        {
            RentalStatus.Reserved => status is RentalStatus.Issued or RentalStatus.Cancelled,
            RentalStatus.Issued => status == RentalStatus.Returned,
            _ => false
        };
        if (!allowed) return (true, "Dozvoljeni redoslijed je rezervisano → izdato → vraćeno; rezervacija se može otkazati prije izdavanja.");
        if (status == RentalStatus.Issued && row.EndDate < DateOnly.FromDateTime(DateTime.UtcNow))
            return (true, "Isteklu rezervaciju nije moguće izdati.");
        row.Status = status;
        await db.SaveChangesAsync();
        return (true, null);
    }

    private static RentalReservationResponse ToResponse(RentalReservation x) => new(x.Id, x.UserId,
        $"{x.User.FirstName} {x.User.LastName}", x.ProductVariantId, x.ProductVariant.Product.Name, x.ProductVariant.Sku,
        x.ProductVariant.Size?.Name ?? "Nije određena", x.ShopId, x.Shop.Name, x.StartDate, x.EndDate, x.Quantity,
        x.DailyRate, x.Status, x.CreatedAtUtc);
}
