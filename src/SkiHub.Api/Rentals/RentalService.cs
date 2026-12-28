using System.Data;
using Microsoft.EntityFrameworkCore;
using SkiHub.Api.Catalog;
using SkiHub.Api.Data;

namespace SkiHub.Api.Rentals;

public sealed record RentalEquipmentResponse(int VariantId, string Product, string Sku, string Size, decimal DailyRate, int AvailableUnits, int ShopId, string Shop);
public sealed record RentalReservationResponse(int Id, int UserId, string Customer, int VariantId, string Product, string Sku, string Size, int ShopId, string Shop, DateOnly StartDate, DateOnly EndDate, int Quantity, decimal DailyRate, RentalStatus Status, DateTime CreatedAtUtc, DateTime? IssuedAtUtc, string? IssuedBy, DateTime? ReturnedAtUtc, string? ReturnedBy, RentalReturnCondition? ReturnCondition, string? ReturnNotes, decimal LateFee, IReadOnlyList<string> InventoryCodes);
public sealed record RentalReturnRequest(RentalReturnCondition Condition, string Notes, decimal LateFee);
public sealed record CreateRentalRequest(int VariantId, int ShopId, DateOnly StartDate, DateOnly EndDate, int Quantity);

public sealed class RentalService(SkiHubDbContext db)
{
    public async Task<(RentalReservationResponse? Reservation, string? Error)> CreateForCustomerAsync(
        string customerEmail, CreateRentalRequest request)
    {
        var normalizedEmail = customerEmail.Trim().ToUpperInvariant();
        var userId = await db.Users.Where(x => x.NormalizedEmail == normalizedEmail && x.IsActive &&
                x.Role.Name == RoleNames.Customer)
            .Select(x => (int?)x.Id).SingleOrDefaultAsync();
        if (userId is null) return (null, "Aktivan kupac s tom email adresom nije pronađen.");
        return await CreateAsync(userId.Value, request);
    }

    public async Task<IReadOnlyList<RentalEquipmentResponse>> AvailableAsync(DateOnly start, DateOnly end, int? shopId)
    {
        if (end < start || end < DateOnly.FromDateTime(DateTime.UtcNow)) return [];
        var units = db.EquipmentUnits.AsNoTracking().Where(x => (x.Status == EquipmentStatus.Available || x.Status == EquipmentStatus.Rented));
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
                results.Add(new(variant.Id, variant.Product.Name, variant.Sku, VariantDimension.Display(variant), variant.RentalDailyRate,
                    group.Count - reserved, shop.Id, shop.Name));
        }
        return results.OrderBy(x => x.Product).ThenBy(x => x.Size).ToArray();
    }

    public async Task<(RentalReservationResponse? Reservation, string? Error)> CreateAsync(int userId, CreateRentalRequest request)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.StartDate < today || request.EndDate < request.StartDate || request.EndDate.DayNumber - request.StartDate.DayNumber > 30)
            return (null, "Datumi najma nisu ispravni; najam moÅ¾e trajati najviÅ¡e 31 dan.");
        if (request.Quantity is < 1 or > 10) return (null, "KoliÄina mora biti izmeÄ‘u 1 i 10.");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var variant = await db.ProductVariants.Include(x => x.Product).Include(x => x.Size).SingleOrDefaultAsync(x => x.Id == request.VariantId);
        var shop = await db.Shops.SingleOrDefaultAsync(x => x.Id == request.ShopId);
        if (variant is null || shop is null) return (null, "Oprema ili poslovnica nisu pronaÄ‘eni.");
        if (variant.RentalDailyRate <= 0) return (null, "Za ovu varijantu nije postavljena dnevna cijena najma.");
        var fleet = await db.EquipmentUnits.CountAsync(x => x.ProductVariantId == request.VariantId && x.ShopId == request.ShopId && (x.Status == EquipmentStatus.Available || x.Status == EquipmentStatus.Rented));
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
            .Include(x => x.ProductVariant).ThenInclude(x => x.Size).Include(x => x.Shop).Include(x => x.IssuedByUser).Include(x => x.ReturnedByUser).Include(x => x.Units).ThenInclude(x => x.EquipmentUnit).OrderByDescending(x => x.CreatedAtUtc)
            .Skip((int)skip).Take(pageSize).ToListAsync();
        return new(rows.Select(ToResponse).ToArray(), page, pageSize, count);
    }

    public async Task<RentalReservationResponse?> GetAsync(int id)
    {
        var row = await db.RentalReservations.AsNoTracking().Include(x => x.User).Include(x => x.ProductVariant).ThenInclude(x => x.Product)
            .Include(x => x.ProductVariant).ThenInclude(x => x.Size).Include(x => x.Shop).Include(x => x.IssuedByUser).Include(x => x.ReturnedByUser).Include(x => x.Units).ThenInclude(x => x.EquipmentUnit).SingleOrDefaultAsync(x => x.Id == id);
        return row is null ? null : ToResponse(row);
    }

    public async Task<(bool Found, string? Error)> SetStatusAsync(int id, RentalStatus status, int actorUserId, RentalReturnRequest? returnRequest = null)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var row = await db.RentalReservations.Include(x => x.Units).ThenInclude(x => x.EquipmentUnit)
            .SingleOrDefaultAsync(x => x.Id == id);
        if (row is null) return (false, null);
        var allowed = row.Status switch
        {
            RentalStatus.Reserved => status is RentalStatus.Issued or RentalStatus.Cancelled,
            RentalStatus.Issued => status == RentalStatus.Returned,
            _ => false
        };
        if (!allowed) return (true, "Dozvoljeni tok je rezervisano, izdato, pa vraceno; rezervacija se moze otkazati prije izdavanja.");
        if (status == RentalStatus.Issued && row.EndDate < DateOnly.FromDateTime(DateTime.UtcNow))
            return (true, "Isteklu rezervaciju nije moguce izdati.");
        if (status == RentalStatus.Returned)
        {
            if (returnRequest is null || !Enum.IsDefined(returnRequest.Condition))
                return (true, "Pri povratu odaberite stanje opreme.");
            if (returnRequest.LateFee < 0 || returnRequest.LateFee > 9999999999999999.99m || decimal.Round(returnRequest.LateFee, 2) != returnRequest.LateFee)
                return (true, "Naknada mora biti nenegativan iznos sa najvise dvije decimale.");
            if (returnRequest.Notes.Length > 500) return (true, "Napomena pri povratu moze imati najvise 500 znakova.");
        }

        if (status == RentalStatus.Issued)
        {
            var otherUnallocated = await db.RentalReservations.Where(x => x.Id != row.Id &&
                    x.ProductVariantId == row.ProductVariantId && x.ShopId == row.ShopId &&
                    x.StartDate <= row.EndDate && x.EndDate >= row.StartDate &&
                    (x.Status == RentalStatus.Reserved || x.Status == RentalStatus.Issued) &&
                    !db.RentalReservationUnits.Any(link => link.RentalReservationId == x.Id))
                .SumAsync(x => (int?)x.Quantity) ?? 0;
            var allocatedElsewhere = db.RentalReservationUnits.Where(link =>
                    link.Reservation.StartDate <= row.EndDate && link.Reservation.EndDate >= row.StartDate &&
                    (link.Reservation.Status == RentalStatus.Reserved || link.Reservation.Status == RentalStatus.Issued))
                .Select(link => link.EquipmentUnitId);
            var candidates = await db.EquipmentUnits.Where(x => x.ProductVariantId == row.ProductVariantId &&
                    x.ShopId == row.ShopId && x.Status == EquipmentStatus.Available && !allocatedElsewhere.Contains(x.Id))
                .OrderBy(x => x.Id).Take(row.Quantity + (status == RentalStatus.Issued ? otherUnallocated : 0)).ToListAsync();
            if (candidates.Count < row.Quantity + (status == RentalStatus.Issued ? otherUnallocated : 0))
                return (true, "Fizickih komada nema dovoljno da se izdavanje izvrsi bez ugrozavanja drugih aktivnih rezervacija.");
            foreach (var unit in candidates.Take(row.Quantity))
            {
                row.Units.Add(new RentalReservationUnit { EquipmentUnitId = unit.Id, RentalReservationId = row.Id, EquipmentUnit = unit });
                if (status == RentalStatus.Issued)
                {
                    unit.Status = EquipmentStatus.Rented;
                    unit.StatusNote = $"Izdato u rezervaciji #{row.Id}";
                    unit.StatusChangedAtUtc = DateTime.UtcNow;
                    unit.StatusChangedByUserId = actorUserId;
                    db.EquipmentStatusHistory.Add(new EquipmentStatusHistory { EquipmentUnitId = unit.Id, EquipmentUnit = unit,
                        PreviousStatus = EquipmentStatus.Available, Status = EquipmentStatus.Rented, Note = unit.StatusNote,
                        ChangedAtUtc = DateTime.UtcNow, ChangedByUserId = actorUserId });
                }
            }
        }

        if (status == RentalStatus.Issued)
        {
            row.IssuedAtUtc = DateTime.UtcNow;
            row.IssuedByUserId = actorUserId;
        }
        if (status == RentalStatus.Returned)
        {
            foreach (var link in row.Units)
            {
                var unit = link.EquipmentUnit;
                var previous = unit.Status;
                unit.Status = returnRequest!.Condition switch
                {
                    RentalReturnCondition.Good => EquipmentStatus.Available,
                    RentalReturnCondition.NeedsService => EquipmentStatus.Maintenance,
                    RentalReturnCondition.Damaged => EquipmentStatus.Damaged,
                    _ => previous
                };
                var condition = returnRequest.Condition switch
                {
                    RentalReturnCondition.Good => "ispravno",
                    RentalReturnCondition.NeedsService => "za servis",
                    RentalReturnCondition.Damaged => "osteceno",
                    _ => "nepoznato"
                };
                var returnNote = $"Povrat rezervacije #{row.Id}; stanje: {condition}";
                if (!string.IsNullOrWhiteSpace(returnRequest.Notes))
                    returnNote += $"; napomena: {returnRequest.Notes.Trim()}";
                unit.StatusNote = returnNote.Length <= 500 ? returnNote : returnNote[..500];
                unit.StatusChangedAtUtc = DateTime.UtcNow;
                unit.StatusChangedByUserId = actorUserId;
                db.EquipmentStatusHistory.Add(new EquipmentStatusHistory { EquipmentUnitId = unit.Id, EquipmentUnit = unit,
                    PreviousStatus = previous, Status = unit.Status, Note = unit.StatusNote,
                    ChangedAtUtc = DateTime.UtcNow, ChangedByUserId = actorUserId });
            }
            row.ReturnedAtUtc = DateTime.UtcNow;
            row.ReturnedByUserId = actorUserId;
            row.ReturnCondition = returnRequest!.Condition;
            row.ReturnNotes = string.IsNullOrWhiteSpace(returnRequest.Notes) ? null : returnRequest.Notes.Trim();
            row.LateFee = returnRequest.LateFee;
        }
        row.Status = status;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return (true, null);
    }

    private static RentalReservationResponse ToResponse(RentalReservation x) => new(x.Id, x.UserId,
        $"{x.User.FirstName} {x.User.LastName}", x.ProductVariantId, x.ProductVariant.Product.Name, x.ProductVariant.Sku,
        VariantDimension.Display(x.ProductVariant), x.ShopId, x.Shop.Name, x.StartDate, x.EndDate, x.Quantity,
        x.DailyRate, x.Status, x.CreatedAtUtc, x.IssuedAtUtc, x.IssuedByUser is null ? null : $"{x.IssuedByUser.FirstName} {x.IssuedByUser.LastName}",
        x.ReturnedAtUtc, x.ReturnedByUser is null ? null : $"{x.ReturnedByUser.FirstName} {x.ReturnedByUser.LastName}", x.ReturnCondition, x.ReturnNotes, x.LateFee, x.Units.Select(link => link.EquipmentUnit.InventoryCode).ToArray());
}
