namespace SkiHub.Api.Data;

public class AppUser { public int Id { get; set; } public required string Email { get; set; } public required string NormalizedEmail { get; set; } public required string PasswordHash { get; set; } public required string FirstName { get; set; } public required string LastName { get; set; } public int TokenVersion { get; set; } public bool IsActive { get; set; } = true; public int RoleId { get; set; } = 1; public UserRole Role { get; set; } = null!; }
public class UserRole { public int Id { get; set; } public required string Name { get; set; } }

public class Category { public int Id { get; set; } public required string Name { get; set; } }
public class Brand { public int Id { get; set; } public required string Name { get; set; } }
public class CategoryBrand { public int CategoryId { get; set; } public Category Category { get; set; } = null!; public int BrandId { get; set; } public Brand Brand { get; set; } = null!; }
public class EquipmentSize { public int Id { get; set; } public required string Name { get; set; } }
public class SkiResort { public int Id { get; set; } public required string Name { get; set; } }
public class Shop { public int Id { get; set; } public required string Name { get; set; } public int SkiResortId { get; set; } public SkiResort SkiResort { get; set; } = null!; }
public class Product { public int Id { get; set; } public required string Name { get; set; } public int CategoryId { get; set; } public Category Category { get; set; } = null!; public int BrandId { get; set; } public Brand Brand { get; set; } = null!; public string SpecificationsJson { get; set; } = "{}"; }
public class ProductPhoto { public int ProductId { get; set; } public Product Product { get; set; } = null!; public required byte[] Data { get; set; } public required string ContentType { get; set; } }
public class ProductVariant { public int Id { get; set; } public int ProductId { get; set; } public Product Product { get; set; } = null!; public required string Sku { get; set; } public int? SizeId { get; set; } public EquipmentSize? Size { get; set; } public string? SizeLabel { get; set; } public int? LengthCm { get; set; } public decimal SalePrice { get; set; } public decimal RentalDailyRate { get; set; } public int SaleStock { get; set; } }

public static class VariantDimension
{
    public static string Display(ProductVariant variant) => variant.LengthCm is int cm
        ? $"{cm} cm"
        : variant.SizeLabel ?? variant.Size?.Name ?? (variant.Product.CategoryId == CategoryIds.Skis ? "Dužina nije unesena" : "Veličina nije određena");
}
public enum OrderFulfillment { Delivery = 1, Pickup = 2 }
public enum OrderStatus { Received = 1, Processing = 2, Shipped = 3, ReadyForPickup = 4, Completed = 5, Cancelled = 6 }
public class CustomerOrder { public int Id { get; set; } public int UserId { get; set; } public AppUser User { get; set; } = null!; public DateTime CreatedAtUtc { get; set; } public OrderFulfillment Fulfillment { get; set; } public OrderStatus Status { get; set; } public required string Address { get; set; } public decimal Total { get; set; } public List<CustomerOrderItem> Items { get; set; } = []; }
public class CustomerOrderItem { public int Id { get; set; } public int OrderId { get; set; } public CustomerOrder Order { get; set; } = null!; public int ProductVariantId { get; set; } public ProductVariant ProductVariant { get; set; } = null!; public required string ProductName { get; set; } public required string Sku { get; set; } public required string Size { get; set; } public decimal UnitPrice { get; set; } public int Quantity { get; set; } }
public class UserNotification { public int Id { get; set; } public int UserId { get; set; } public AppUser User { get; set; } = null!; public required string EventKey { get; set; } public required string Title { get; set; } public required string Message { get; set; } public DateTime CreatedAtUtc { get; set; } public bool IsRead { get; set; } }
public enum EquipmentStatus { Available = 1, Maintenance = 2, Damaged = 3, Rented = 4 }
public class EquipmentUnit { public int Id { get; set; } public int ProductVariantId { get; set; } public ProductVariant ProductVariant { get; set; } = null!; public int ShopId { get; set; } public Shop Shop { get; set; } = null!; public required string InventoryCode { get; set; } public EquipmentStatus Status { get; set; } public string? StatusNote { get; set; } public DateTime? StatusChangedAtUtc { get; set; } public int? StatusChangedByUserId { get; set; } public AppUser? StatusChangedByUser { get; set; } }
public enum RentalStatus { Reserved = 1, Issued = 2, Returned = 3, Cancelled = 4 }
public enum RentalReturnCondition { Good = 1, NeedsService = 2, Damaged = 3 }
public class RentalReservation { public List<RentalReservationUnit> Units { get; set; } = []; public int Id { get; set; } public int UserId { get; set; } public AppUser User { get; set; } = null!; public int ProductVariantId { get; set; } public ProductVariant ProductVariant { get; set; } = null!; public int ShopId { get; set; } public Shop Shop { get; set; } = null!; public DateOnly StartDate { get; set; } public DateOnly EndDate { get; set; } public int Quantity { get; set; } public decimal DailyRate { get; set; } public RentalStatus Status { get; set; } public DateTime CreatedAtUtc { get; set; } public DateTime? IssuedAtUtc { get; set; } public int? IssuedByUserId { get; set; } public AppUser? IssuedByUser { get; set; } public DateTime? ReturnedAtUtc { get; set; } public int? ReturnedByUserId { get; set; } public AppUser? ReturnedByUser { get; set; } public RentalReturnCondition? ReturnCondition { get; set; } public string? ReturnNotes { get; set; } public decimal LateFee { get; set; } }
public class EquipmentStatusHistory { public int Id { get; set; } public int EquipmentUnitId { get; set; } public EquipmentUnit EquipmentUnit { get; set; } = null!; public EquipmentStatus PreviousStatus { get; set; } public EquipmentStatus Status { get; set; } public required string Note { get; set; } public DateTime ChangedAtUtc { get; set; } public int ChangedByUserId { get; set; } public AppUser ChangedByUser { get; set; } = null!; }
public class RentalReservationUnit { public int RentalReservationId { get; set; } public RentalReservation Reservation { get; set; } = null!; public int EquipmentUnitId { get; set; } public EquipmentUnit EquipmentUnit { get; set; } = null!; }
public class ResortDailyCapacity { public int Id { get; set; } public int SkiResortId { get; set; } public SkiResort SkiResort { get; set; } = null!; public DateOnly Date { get; set; } public int Capacity { get; set; } public int Reserved { get; set; } }
