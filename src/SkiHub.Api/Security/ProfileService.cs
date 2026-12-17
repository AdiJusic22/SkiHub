using Microsoft.EntityFrameworkCore;
using SkiHub.Api.Data;

namespace SkiHub.Api.Security;

public sealed record ProfileResponse(int Id, string Email, string FirstName, string LastName, string Role);

public sealed class ProfileService(SkiHubDbContext db)
{
    public Task<ProfileResponse?> GetAsync(int userId) =>
        db.Users.AsNoTracking()
            .Where(user => user.Id == userId && user.IsActive)
            .Select(user => new ProfileResponse(user.Id, user.Email, user.FirstName, user.LastName, user.Role.Name))
            .SingleOrDefaultAsync();
}
