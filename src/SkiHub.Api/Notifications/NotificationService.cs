using Microsoft.EntityFrameworkCore;
using SkiHub.Api.Catalog;
using SkiHub.Api.Data;

namespace SkiHub.Api.Notifications;

public sealed record NotificationResponse(int Id, string Title, string Message, DateTime CreatedAtUtc, bool IsRead);

public sealed class NotificationService(SkiHubDbContext db)
{
    public async Task<PagedResponse<NotificationResponse>> ListAsync(int userId, int page, int pageSize)
    {
        var query = db.UserNotifications.AsNoTracking().Where(x => x.UserId == userId);
        var count = await query.CountAsync();
        var skip = (long)(page - 1) * pageSize;
        var items = skip >= count ? [] : await query.OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id)
            .Skip((int)skip).Take(pageSize)
            .Select(x => new NotificationResponse(x.Id, x.Title, x.Message, x.CreatedAtUtc, x.IsRead)).ToListAsync();
        return new(items, page, pageSize, count);
    }

    public async Task<bool> MarkReadAsync(int userId, int notificationId)
    {
        var affected = await db.UserNotifications.Where(x => x.UserId == userId && x.Id == notificationId)
            .ExecuteUpdateAsync(x => x.SetProperty(n => n.IsRead, true));
        return affected > 0;
    }
}
