namespace SkiHub.Api.Data;

public class AppUser { public int Id { get; set; } public required string Email { get; set; } public required string NormalizedEmail { get; set; } public required string PasswordHash { get; set; } public required string FirstName { get; set; } public required string LastName { get; set; } public int TokenVersion { get; set; } public bool IsActive { get; set; } = true; public int RoleId { get; set; } = 1; public UserRole Role { get; set; } = null!; }
public class UserRole { public int Id { get; set; } public required string Name { get; set; } }

public class Category { public int Id { get; set; } public required string Name { get; set; } }
public class Brand { public int Id { get; set; } public required string Name { get; set; } }
public class EquipmentSize { public int Id { get; set; } public required string Name { get; set; } }
public class SkiResort { public int Id { get; set; } public required string Name { get; set; } }
public class Shop { public int Id { get; set; } public required string Name { get; set; } public int SkiResortId { get; set; } public SkiResort SkiResort { get; set; } = null!; }
public class Product { public int Id { get; set; } public required string Name { get; set; } public int CategoryId { get; set; } public Category Category { get; set; } = null!; public int BrandId { get; set; } public Brand Brand { get; set; } = null!; }
public class ProductPhoto { public int ProductId { get; set; } public Product Product { get; set; } = null!; public required byte[] Data { get; set; } public required string ContentType { get; set; } }
public class ProductVariant { public int Id { get; set; } public int ProductId { get; set; } public Product Product { get; set; } = null!; public required string Sku { get; set; } public int? SizeId { get; set; } public EquipmentSize? Size { get; set; } public decimal SalePrice { get; set; } public int SaleStock { get; set; } }
public enum EquipmentStatus { Available = 1, Maintenance = 2, Damaged = 3 }
public class EquipmentUnit { public int Id { get; set; } public int ProductVariantId { get; set; } public ProductVariant ProductVariant { get; set; } = null!; public int ShopId { get; set; } public Shop Shop { get; set; } = null!; public required string InventoryCode { get; set; } public EquipmentStatus Status { get; set; } }
public class ResortDailyCapacity { public int Id { get; set; } public int SkiResortId { get; set; } public SkiResort SkiResort { get; set; } = null!; public DateOnly Date { get; set; } public int Capacity { get; set; } public int Reserved { get; set; } }
