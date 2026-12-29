using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SkiHub.Api.Data;

namespace SkiHub.Api.SkiPasses;

public sealed record CreateSkiPassReservationRequest(int TypeId, DateOnly StartDate, int Quantity);
public sealed record CreateAdminSkiPassReservationRequest(string CustomerEmail, int TypeId, DateOnly StartDate, int Quantity);
public sealed record SkiPassAvailabilityDay(DateOnly Date, int Capacity, int Reserved, int Available);
public sealed record SkiPassReservationResponse(int Id, int UserId, string Customer, int TypeId, string Type, string Resort,
    DateOnly StartDate, DateOnly EndDate, int Quantity, decimal UnitPrice, decimal Total, SkiPassReservationStatus Status, DateTime CreatedAtUtc,
    IReadOnlyList<string>? QrCodes = null);

public sealed class SkiPassReservationService(SkiHubDbContext db)
{
    public async Task<(IReadOnlyList<SkiPassAvailabilityDay>? Days, string? Error)> AvailabilityAsync(int typeId, DateOnly startDate)
    {
        var type = await db.SkiPassTypes.AsNoTracking().SingleOrDefaultAsync(x => x.Id == typeId && x.IsActive);
        if (type is null) return (null, "Odabrana vrsta karte nije aktivna ili ne postoji.");
        if (startDate < DateOnly.FromDateTime(DateTime.UtcNow)) return (null, "Datum početka ne može biti u prošlosti.");
        var endDate = startDate.AddDays(type.DurationDays - 1);
        var capacity = await db.ResortDailyCapacities.AsNoTracking()
            .Where(x => x.SkiResortId == type.SkiResortId && x.Date >= startDate && x.Date <= endDate)
            .ToDictionaryAsync(x => x.Date, x => new { x.Capacity, x.Reserved });
        var days = Enumerable.Range(0, type.DurationDays).Select(offset =>
        {
            var date = startDate.AddDays(offset);
            var row = capacity.GetValueOrDefault(date);
            var limit = row?.Capacity ?? 250;
            var reserved = row?.Reserved ?? 0;
            return new SkiPassAvailabilityDay(date, limit, reserved, Math.Max(0, limit - reserved));
        }).ToArray();
        return (days, null);
    }

    public async Task<(SkiPassReservationResponse? Reservation, string? Error)> CreateAsync(int userId, CreateSkiPassReservationRequest request)
    {
        if (request.Quantity is < 1 or > 250) return (null, "Količina mora biti između 1 i 250.");
        var type = await db.SkiPassTypes.AsNoTracking().Include(x => x.SkiResort)
            .SingleOrDefaultAsync(x => x.Id == request.TypeId && x.IsActive);
        if (type is null) return (null, "Odabrana vrsta karte nije aktivna ili ne postoji.");
        if (request.StartDate < DateOnly.FromDateTime(DateTime.UtcNow)) return (null, "Datum početka ne može biti u prošlosti.");
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId && x.IsActive);
        if (user is null) return (null, "Korisnički račun nije aktivan.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var endDate = request.StartDate.AddDays(type.DurationDays - 1);
            var days = Enumerable.Range(0, type.DurationDays).Select(offset => request.StartDate.AddDays(offset)).ToArray();
            var rows = await db.ResortDailyCapacities
                .Where(x => x.SkiResortId == type.SkiResortId && x.Date >= request.StartDate && x.Date <= endDate)
                .ToDictionaryAsync(x => x.Date);
            foreach (var date in days)
            {
                if (!rows.TryGetValue(date, out var row))
                {
                    row = new ResortDailyCapacity { SkiResortId = type.SkiResortId, Date = date, Capacity = 250, Reserved = 0 };
                    db.ResortDailyCapacities.Add(row);
                    rows.Add(date, row);
                }
                if (row.Capacity - row.Reserved < request.Quantity)
                    return (null, $"Nema dovoljno kapaciteta za {date:yyyy-MM-dd}; preostalo je {Math.Max(0, row.Capacity - row.Reserved)}.");
            }
            foreach (var row in rows.Values) row.Reserved += request.Quantity;
            var reservation = new SkiPassReservation
            {
                UserId = userId, SkiPassTypeId = type.Id, StartDate = request.StartDate, EndDate = endDate,
                Quantity = request.Quantity, UnitPrice = type.Price, Status = SkiPassReservationStatus.Reserved,
                CreatedAtUtc = DateTime.UtcNow
            };
            db.SkiPassReservations.Add(reservation);
            var qrCodes = new List<string>(request.Quantity);
            for (var number = 1; number <= request.Quantity; number++)
            {
                var qrCode = $"SKIHUB1:{Convert.ToHexString(RandomNumberGenerator.GetBytes(32))}";
                var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(qrCode)));
                qrCodes.Add(qrCode);
                db.SkiPassTickets.Add(new SkiPassTicket
                {
                    Reservation = reservation,
                    TicketNumber = number,
                    TokenHash = tokenHash,
                    Status = SkiPassTicketStatus.Active,
                    IssuedAtUtc = DateTime.UtcNow
                });
            }
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return (Map(reservation, user, type, qrCodes), null);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            return (null, "Kapacitet se upravo mijenja. Osvježite dostupnost i pokušajte ponovo.");
        }
    }

    public async Task<(SkiPassReservationResponse? Reservation, string? Error)> CreateForCustomerAsync(string email, CreateSkiPassReservationRequest request)
    {
        var normalizedEmail = email.Trim().ToUpperInvariant();
        var userId = await db.Users.Where(x => x.NormalizedEmail == normalizedEmail && x.IsActive).Select(x => (int?)x.Id).SingleOrDefaultAsync();
        if (userId is null) return (null, "Aktivan kupac s tom e-mail adresom nije pronađen.");
        return await CreateAsync(userId.Value, request);
    }

    public async Task<(IReadOnlyList<SkiPassReservationResponse> Items, int Total)> ListAsync(int? userId, int page, int pageSize)
    {
        var query = db.SkiPassReservations.AsNoTracking().AsQueryable();
        if (userId.HasValue) query = query.Where(x => x.UserId == userId.Value);
        var total = await query.CountAsync();
        var items = await query.Include(x => x.User).Include(x => x.SkiPassType).ThenInclude(x => x.SkiResort)
            .OrderByDescending(x => x.CreatedAtUtc).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new SkiPassReservationResponse(x.Id, x.UserId, x.User.Email, x.SkiPassTypeId,
                x.SkiPassType.Name, x.SkiPassType.SkiResort.Name, x.StartDate, x.EndDate, x.Quantity,
                x.UnitPrice, x.UnitPrice * x.Quantity, x.Status, x.CreatedAtUtc, null)).ToArrayAsync();
        return (items, total);
    }

    public async Task<SkiPassReservationResponse?> GetAsync(int id, int? userId)
    {
        var query = db.SkiPassReservations.AsNoTracking().Where(x => x.Id == id);
        if (userId.HasValue) query = query.Where(x => x.UserId == userId.Value);
        return await query.Include(x => x.User).Include(x => x.SkiPassType).ThenInclude(x => x.SkiResort)
            .Select(x => new SkiPassReservationResponse(x.Id, x.UserId, x.User.Email, x.SkiPassTypeId,
                x.SkiPassType.Name, x.SkiPassType.SkiResort.Name, x.StartDate, x.EndDate, x.Quantity,
                x.UnitPrice, x.UnitPrice * x.Quantity, x.Status, x.CreatedAtUtc, null)).SingleOrDefaultAsync();
    }

    public async Task<(bool Found, string? Error)> CancelAsync(int id, int? ownerId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var reservation = await db.SkiPassReservations.Include(x => x.SkiPassType)
            .SingleOrDefaultAsync(x => x.Id == id && (!ownerId.HasValue || x.UserId == ownerId.Value));
        if (reservation is null) return (false, null);
        if (reservation.Status != SkiPassReservationStatus.Reserved) return (true, "Samo aktivnu rezervaciju je moguće otkazati.");
        var rows = await db.ResortDailyCapacities.Where(x => x.SkiResortId == reservation.SkiPassType.SkiResortId &&
            x.Date >= reservation.StartDate && x.Date <= reservation.EndDate).ToArrayAsync();
        foreach (var row in rows) row.Reserved = Math.Max(0, row.Reserved - reservation.Quantity);
        var tickets = await db.SkiPassTickets.Where(x => x.ReservationId == reservation.Id && x.Status == SkiPassTicketStatus.Active).ToArrayAsync();
        foreach (var ticket in tickets) ticket.Status = SkiPassTicketStatus.Revoked;
        reservation.Status = SkiPassReservationStatus.Cancelled;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return (true, null);
    }

    private static SkiPassReservationResponse Map(SkiPassReservation reservation, AppUser user, SkiPassType type,
        IReadOnlyList<string>? qrCodes = null) =>
        new(reservation.Id, user.Id, user.Email, type.Id, type.Name, type.SkiResort.Name, reservation.StartDate,
            reservation.EndDate, reservation.Quantity, reservation.UnitPrice, reservation.UnitPrice * reservation.Quantity,
            reservation.Status, reservation.CreatedAtUtc, qrCodes);
}
