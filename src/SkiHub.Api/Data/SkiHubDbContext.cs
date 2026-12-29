using Microsoft.EntityFrameworkCore;

namespace SkiHub.Api.Data;

public class SkiHubDbContext(DbContextOptions<SkiHubDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<CategoryBrand> CategoryBrands => Set<CategoryBrand>();
    public DbSet<EquipmentSize> EquipmentSizes => Set<EquipmentSize>();
    public DbSet<SkiResort> SkiResorts => Set<SkiResort>();
    public DbSet<Shop> Shops => Set<Shop>();
    public DbSet<SkiPassType> SkiPassTypes => Set<SkiPassType>();
    public DbSet<SkiPassReservation> SkiPassReservations => Set<SkiPassReservation>();
    public DbSet<SkiPassTicket> SkiPassTickets => Set<SkiPassTicket>();
    public DbSet<SkiPassTicketValidation> SkiPassTicketValidations => Set<SkiPassTicketValidation>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductPhoto> ProductPhotos => Set<ProductPhoto>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<CustomerOrder> CustomerOrders => Set<CustomerOrder>();
    public DbSet<CustomerOrderItem> CustomerOrderItems => Set<CustomerOrderItem>();
    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();
    public DbSet<EquipmentUnit> EquipmentUnits => Set<EquipmentUnit>();
    public DbSet<RentalReservation> RentalReservations => Set<RentalReservation>();
    public DbSet<RentalReservationUnit> RentalReservationUnits => Set<RentalReservationUnit>();
    public DbSet<EquipmentStatusHistory> EquipmentStatusHistory => Set<EquipmentStatusHistory>();
    public DbSet<ResortDailyCapacity> ResortDailyCapacities => Set<ResortDailyCapacity>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<AppUser>().Property(x => x.Email).HasMaxLength(256).IsRequired();
        model.Entity<AppUser>().Property(x => x.NormalizedEmail).HasMaxLength(256).IsRequired();
        model.Entity<AppUser>().HasIndex(x => x.NormalizedEmail).IsUnique();
        model.Entity<AppUser>().Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        model.Entity<AppUser>().Property(x => x.LastName).HasMaxLength(100).IsRequired();
        model.Entity<AppUser>().Property(x => x.PasswordHash).HasMaxLength(512).IsRequired();
        model.Entity<UserRole>().Property(x => x.Name).HasMaxLength(50).IsRequired();
        model.Entity<UserRole>().HasIndex(x => x.Name).IsUnique();
        model.Entity<UserRole>().HasData(
            new UserRole { Id = 1, Name = RoleNames.Customer },
            new UserRole { Id = 2, Name = RoleNames.Admin },
            new UserRole { Id = 3, Name = RoleNames.RentalEmployee },
            new UserRole { Id = 4, Name = RoleNames.TicketOperator });
        model.Entity<AppUser>().Property(x => x.RoleId).HasDefaultValue(1);
        model.Entity<AppUser>().HasOne(x => x.Role).WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Category>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        model.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Skije" },
            new Category { Id = 2, Name = "Pancerice" },
            new Category { Id = 3, Name = "Kacige" },
            new Category { Id = 4, Name = "Štapovi" },
            new Category { Id = 5, Name = "Rukavice" },
            new Category { Id = 6, Name = "Brile" });
        model.Entity<Brand>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        model.Entity<CategoryBrand>().HasKey(x => new { x.CategoryId, x.BrandId });
        model.Entity<CategoryBrand>().HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<CategoryBrand>().HasOne(x => x.Brand).WithMany().HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<EquipmentSize>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        model.Entity<EquipmentSize>().HasIndex(x => x.Name).IsUnique();
        model.Entity<SkiResort>().Property(x => x.Name).HasMaxLength(160).IsRequired();
        model.Entity<Shop>().Property(x => x.Name).HasMaxLength(160).IsRequired();
        model.Entity<Shop>().HasOne(x => x.SkiResort).WithMany().HasForeignKey(x => x.SkiResortId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<SkiPassType>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        model.Entity<SkiPassType>().Property(x => x.Price).HasPrecision(18, 2);
        model.Entity<SkiPassType>().HasIndex(x => new { x.SkiResortId, x.Name }).IsUnique();
        model.Entity<SkiPassType>().HasOne(x => x.SkiResort).WithMany().HasForeignKey(x => x.SkiResortId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<SkiPassType>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_SkiPassType_DurationDays", "[DurationDays] >= 1 AND [DurationDays] <= 14");
            t.HasCheckConstraint("CK_SkiPassType_Price", "[Price] >= 0");
        });
        model.Entity<SkiPassReservation>().Property(x => x.UnitPrice).HasPrecision(18, 2);
        model.Entity<SkiPassReservation>().HasIndex(x => new { x.SkiPassTypeId, x.StartDate, x.Status });
        model.Entity<SkiPassReservation>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<SkiPassReservation>().HasOne(x => x.SkiPassType).WithMany().HasForeignKey(x => x.SkiPassTypeId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<SkiPassReservation>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_SkiPassReservation_Dates", "[EndDate] >= [StartDate]");
            t.HasCheckConstraint("CK_SkiPassReservation_Quantity", "[Quantity] > 0");
            t.HasCheckConstraint("CK_SkiPassReservation_UnitPrice", "[UnitPrice] >= 0");
        });
        model.Entity<SkiPassTicket>().Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        model.Entity<SkiPassTicket>().HasIndex(x => x.TokenHash).IsUnique();
        model.Entity<SkiPassTicket>().HasIndex(x => new { x.ReservationId, x.TicketNumber }).IsUnique();
        model.Entity<SkiPassTicket>().HasOne(x => x.Reservation).WithMany().HasForeignKey(x => x.ReservationId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<SkiPassTicket>().HasOne(x => x.RedeemedByUser).WithMany().HasForeignKey(x => x.RedeemedByUserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<SkiPassTicket>().ToTable(t => t.HasCheckConstraint("CK_SkiPassTicket_Number", "[TicketNumber] > 0"));
        model.Entity<SkiPassTicketValidation>().HasIndex(x => new { x.TicketId, x.ValidatedDate }).IsUnique();
        model.Entity<SkiPassTicketValidation>().HasOne(x => x.Ticket).WithMany().HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<SkiPassTicketValidation>().HasOne(x => x.ValidatedByUser).WithMany().HasForeignKey(x => x.ValidatedByUserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Product>().Property(x => x.Name).HasMaxLength(200).IsRequired();
        model.Entity<Product>().Property(x => x.SpecificationsJson).HasColumnType("nvarchar(max)").IsRequired();
        model.Entity<Product>().HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Product>().HasOne(x => x.Brand).WithMany().HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ProductPhoto>().HasKey(x => x.ProductId);
        model.Entity<ProductPhoto>().Property(x => x.ContentType).HasMaxLength(30).IsRequired();
        model.Entity<ProductPhoto>().Property(x => x.Data).IsRequired();
        model.Entity<ProductPhoto>().HasOne(x => x.Product).WithOne().HasForeignKey<ProductPhoto>(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<ProductVariant>().Property(x => x.Sku).HasMaxLength(80).IsRequired();
        model.Entity<ProductVariant>().Property(x => x.SizeLabel).HasMaxLength(120);
        model.Entity<ProductVariant>().HasIndex(x => x.Sku).IsUnique();
        model.Entity<ProductVariant>().HasOne(x => x.Size).WithMany().HasForeignKey(x => x.SizeId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ProductVariant>().Property(x => x.SalePrice).HasPrecision(18, 2);
        model.Entity<ProductVariant>().Property(x => x.RentalDailyRate).HasPrecision(18, 2);
        model.Entity<ProductVariant>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_ProductVariant_Price", "[SalePrice] >= 0 AND [RentalDailyRate] >= 0");
            t.HasCheckConstraint("CK_ProductVariant_Stock", "[SaleStock] >= 0");
            t.HasCheckConstraint("CK_ProductVariant_SkiLength", "[LengthCm] IS NULL OR ([LengthCm] >= 50 AND [LengthCm] <= 250)");
        });
        model.Entity<ProductVariant>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<CustomerOrder>().Property(x => x.Address).HasMaxLength(500).IsRequired();
        model.Entity<CustomerOrder>().Property(x => x.Total).HasPrecision(18, 2);
        model.Entity<CustomerOrder>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<CustomerOrderItem>().Property(x => x.ProductName).HasMaxLength(200).IsRequired();
        model.Entity<CustomerOrderItem>().Property(x => x.Sku).HasMaxLength(80).IsRequired();
        model.Entity<CustomerOrderItem>().Property(x => x.Size).HasMaxLength(120).IsRequired();
        model.Entity<CustomerOrderItem>().Property(x => x.UnitPrice).HasPrecision(18, 2);
        model.Entity<CustomerOrderItem>().HasOne(x => x.Order).WithMany(x => x.Items).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<CustomerOrderItem>().HasOne(x => x.ProductVariant).WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<UserNotification>().Property(x => x.EventKey).HasMaxLength(100).IsRequired();
        model.Entity<UserNotification>().HasIndex(x => x.EventKey).IsUnique();
        model.Entity<UserNotification>().Property(x => x.Title).HasMaxLength(160).IsRequired();
        model.Entity<UserNotification>().Property(x => x.Message).HasMaxLength(500).IsRequired();
        model.Entity<UserNotification>().HasIndex(x => new { x.UserId, x.CreatedAtUtc });
        model.Entity<UserNotification>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<EquipmentUnit>().Property(x => x.InventoryCode).HasMaxLength(80).IsRequired();
        model.Entity<EquipmentUnit>().Property(x => x.StatusNote).HasMaxLength(500);
        model.Entity<EquipmentUnit>().HasOne(x => x.StatusChangedByUser).WithMany().HasForeignKey(x => x.StatusChangedByUserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<EquipmentUnit>().HasIndex(x => x.InventoryCode).IsUnique();
        model.Entity<EquipmentUnit>().HasOne(x => x.ProductVariant).WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<EquipmentUnit>().HasOne(x => x.Shop).WithMany().HasForeignKey(x => x.ShopId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<RentalReservation>().Property(x => x.DailyRate).HasPrecision(18, 2);
        model.Entity<RentalReservation>().Property(x => x.LateFee).HasPrecision(18, 2);
        model.Entity<RentalReservation>().Property(x => x.ReturnNotes).HasMaxLength(500);
        model.Entity<RentalReservation>().ToTable(t => t.HasCheckConstraint("CK_RentalReservation_LateFee", "[LateFee] >= 0"));
        model.Entity<RentalReservation>().HasOne(x => x.IssuedByUser).WithMany().HasForeignKey(x => x.IssuedByUserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<RentalReservation>().HasOne(x => x.ReturnedByUser).WithMany().HasForeignKey(x => x.ReturnedByUserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<RentalReservation>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<RentalReservation>().HasOne(x => x.ProductVariant).WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<RentalReservation>().HasOne(x => x.Shop).WithMany().HasForeignKey(x => x.ShopId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<RentalReservation>().HasIndex(x => new { x.ShopId, x.ProductVariantId, x.StartDate, x.EndDate, x.Status });
        model.Entity<RentalReservation>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_RentalReservation_Dates", "[EndDate] >= [StartDate]");
            t.HasCheckConstraint("CK_RentalReservation_Quantity", "[Quantity] > 0");
        });
        model.Entity<EquipmentStatusHistory>().Property(x => x.Note).HasMaxLength(500).IsRequired();
        model.Entity<EquipmentStatusHistory>().HasOne(x => x.EquipmentUnit).WithMany().HasForeignKey(x => x.EquipmentUnitId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<EquipmentStatusHistory>().HasOne(x => x.ChangedByUser).WithMany().HasForeignKey(x => x.ChangedByUserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<EquipmentStatusHistory>().HasIndex(x => new { x.EquipmentUnitId, x.ChangedAtUtc });
        model.Entity<RentalReservationUnit>().HasKey(x => new { x.RentalReservationId, x.EquipmentUnitId });
        model.Entity<RentalReservationUnit>().HasOne(x => x.Reservation).WithMany(x => x.Units).HasForeignKey(x => x.RentalReservationId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<RentalReservationUnit>().HasOne(x => x.EquipmentUnit).WithMany().HasForeignKey(x => x.EquipmentUnitId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ResortDailyCapacity>().HasIndex(x => new { x.SkiResortId, x.Date }).IsUnique();
        model.Entity<ResortDailyCapacity>().HasOne(x => x.SkiResort).WithMany().HasForeignKey(x => x.SkiResortId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ResortDailyCapacity>().ToTable(t => t.HasCheckConstraint("CK_Capacity_Range", "[Capacity] >= 0 AND [Reserved] >= 0 AND [Reserved] <= [Capacity]"));
    }
}
