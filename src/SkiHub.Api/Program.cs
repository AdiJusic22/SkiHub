using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SkiHub.Api.Data;
using SkiHub.Api.Security;
using SkiHub.Api.Catalog;
using SkiHub.Api.Orders;
using SkiHub.Api.Messaging;
using SkiHub.Api.Notifications;
using SkiHub.Api.Rentals;
using SkiHub.Api.SkiPasses;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration["DATABASE_CONNECTION"]
    ?? throw new InvalidOperationException("DATABASE_CONNECTION is required.");
var jwtKey = builder.Configuration["JWT_KEY"]
    ?? throw new InvalidOperationException("JWT_KEY is required.");
if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("JWT_KEY must contain at least 32 bytes.");

builder.Services.AddDbContext<SkiHubDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ProfileService>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<VariantService>();
builder.Services.AddScoped<ProductPhotoService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddSingleton<OrderEventPublisher>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<RentalService>();
builder.Services.AddScoped<RentalInventoryService>();
builder.Services.AddScoped<SkiPassService>();
builder.Services.AddScoped<SkiPassReservationService>();
builder.Services.AddControllers();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = "SkiHub",
        ValidateAudience = true, ValidAudience = "SkiHub",
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ValidateLifetime = true, ClockSkew = TimeSpan.Zero
    };
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var principal = context.Principal;
            if (!int.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
                !int.TryParse(principal?.FindFirstValue("token_version"), out var tokenVersion))
            {
                context.Fail("Invalid token.");
                return;
            }
            var db = context.HttpContext.RequestServices.GetRequiredService<SkiHubDbContext>();
            var role = principal?.FindFirstValue(ClaimTypes.Role);
            if (role is null || !await db.Users.AnyAsync(u => u.Id == userId && u.IsActive && u.TokenVersion == tokenVersion && u.Role.Name == role))
                context.Fail("Session is no longer valid.");
        }
    };
});
builder.Services.AddAuthorization();
var app = builder.Build();
if (args.Length == 1 && args[0] == "--seed-admin")
{
    using var scope = app.Services.CreateScope();
    await AdminSeeder.CreateAsync(scope.ServiceProvider, app.Configuration);
    return;
}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.Run();
