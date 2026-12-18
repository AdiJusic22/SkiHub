using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SkiHub.Api.Data;

namespace SkiHub.Api.Security;

public static class AdminSeeder
{
    public static async Task CreateAsync(IServiceProvider services, IConfiguration config)
    {
        var email = config["SEED_ADMIN_EMAIL"]?.Trim();
        var password = config["SEED_ADMIN_PASSWORD"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || password.Length < 8)
            throw new InvalidOperationException("SEED_ADMIN_EMAIL and SEED_ADMIN_PASSWORD (at least 8 characters) are required.");

        var db = services.GetRequiredService<SkiHubDbContext>();
        var normalizedEmail = email.ToUpperInvariant();
        var existing = await db.Users.Include(x => x.Role).SingleOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail);
        if (existing is not null)
        {
            if (existing.Role.Name != RoleNames.Admin)
                throw new InvalidOperationException("A non-administrator account already uses this email. No account was changed.");
            services.GetRequiredService<ILoggerFactory>().CreateLogger("AdminSeeder")
                .LogInformation("The administrator account already exists; it was not changed.");
            return;
        }
        var adminRole = await db.UserRoles.SingleAsync(x => x.Name == RoleNames.Admin);
        var admin = new AppUser
        {
            Email = email, NormalizedEmail = normalizedEmail, FirstName = "SkiHub",
            LastName = "Administrator", PasswordHash = "", RoleId = adminRole.Id
        };
        admin.PasswordHash = services.GetRequiredService<IPasswordHasher<AppUser>>().HashPassword(admin, password);
        db.Users.Add(admin);
        await db.SaveChangesAsync();
        services.GetRequiredService<ILoggerFactory>().CreateLogger("AdminSeeder")
            .LogInformation("The administrator account was created.");
    }
}
