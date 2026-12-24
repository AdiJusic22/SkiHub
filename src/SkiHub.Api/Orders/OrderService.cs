using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.EntityFrameworkCore;
using SkiHub.Api.Data;
using SkiHub.Api.Catalog;
using SkiHub.Api.Messaging;
using SkiHub.Contracts;

namespace SkiHub.Api.Orders;

public sealed class PlaceOrderRequest
{
    [Required] public OrderFulfillment? Fulfillment { get; set; }
    [MaxLength(500)] public string Address { get; set; } = "";
    [Required, MinLength(1), MaxLength(50)] public List<OrderLineRequest> Items { get; set; } = [];
}
public sealed class OrderLineRequest
{
    [Range(1, int.MaxValue)] public int VariantId { get; set; }
    [Range(1, 100)] public int Quantity { get; set; }
}
public sealed record OrderItemResponse(int VariantId, string Product, string Sku, string Size, decimal UnitPrice, int Quantity);
public sealed record OrderResponse(int Id, DateTime CreatedAtUtc, string Customer, string Email, OrderFulfillment Fulfillment, OrderStatus Status, string Address, decimal Total, IReadOnlyList<OrderItemResponse> Items);

public sealed class OrderService(SkiHubDbContext db, OrderEventPublisher publisher, ILogger<OrderService> logger)
{
    public async Task<(OrderResponse? Order, string? Error)> PlaceAsync(int userId, PlaceOrderRequest request)
    {
        if (!Enum.IsDefined(request.Fulfillment!.Value)) return (null, "Odaberite dostavu ili lično preuzimanje.");
        var address = request.Address.Trim();
        if (request.Fulfillment == OrderFulfillment.Delivery && string.IsNullOrWhiteSpace(address)) return (null, "Za dostavu unesite adresu.");
        if (request.Fulfillment == OrderFulfillment.Pickup) address = "Lično preuzimanje";
        var quantities = request.Items.GroupBy(x => x.VariantId).ToDictionary(x => x.Key, x => x.Sum(y => y.Quantity));
        if (quantities.Values.Any(x => x > 100)) return (null, "Količina jedne varijante ne može biti veća od 100.");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var variants = await db.ProductVariants.Include(x => x.Product).Include(x => x.Size)
            .Where(x => quantities.Keys.Contains(x.Id)).OrderBy(x => x.Id).ToListAsync();
        if (variants.Count != quantities.Count) return (null, "Jedan ili više proizvoda više nisu dostupni.");
        foreach (var variant in variants)
            if (variant.SaleStock < quantities[variant.Id]) return (null, $"Nema dovoljno zalihe za SKU {variant.Sku}.");

        var order = new CustomerOrder { UserId = userId, CreatedAtUtc = DateTime.UtcNow, Fulfillment = request.Fulfillment.Value, Status = OrderStatus.Received, Address = address };
        foreach (var variant in variants)
        {
            var quantity = quantities[variant.Id];
            variant.SaleStock -= quantity;
            order.Items.Add(new CustomerOrderItem { ProductVariantId = variant.Id, ProductName = variant.Product.Name, Sku = variant.Sku,
                Size = variant.Size?.Name ?? "Nije određena", UnitPrice = variant.SalePrice, Quantity = quantity });
            order.Total += variant.SalePrice * quantity;
        }
        db.CustomerOrders.Add(order);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        await NotifyAsync(order);
        return (await GetAsync(order.Id), null);
    }

    public async Task<PagedResponse<OrderResponse>> ListAsync(int? userId, int page, int pageSize)
    {
        var query = db.CustomerOrders.AsNoTracking().AsQueryable();
        if (userId.HasValue) query = query.Where(x => x.UserId == userId.Value);
        var count = await query.CountAsync();
        var skip = (long)(page - 1) * pageSize;
        var entities = skip >= count ? [] : await query.Include(x => x.User).Include(x => x.Items)
            .OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id)
            .Skip((int)skip).Take(pageSize).ToListAsync();
        return new(entities.Select(ToResponse).ToArray(), page, pageSize, count);
    }

    public async Task<OrderResponse?> GetAsync(int id, int? userId = null)
    {
        var query = db.CustomerOrders.AsNoTracking().Include(x => x.User).Include(x => x.Items).Where(x => x.Id == id);
        if (userId.HasValue) query = query.Where(x => x.UserId == userId.Value);
        var order = await query.SingleOrDefaultAsync();
        return order is null ? null : ToResponse(order);
    }

    public async Task<(bool Found, string? Error)> SetStatusAsync(int id, OrderStatus status)
    {
        if (!Enum.IsDefined(status)) return (true, "Nepoznat status narudžbe.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.CustomerOrders.Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == id);
        if (order is null) return (false, null);
        var allowed = order.Status switch
        {
            OrderStatus.Received => status is OrderStatus.Processing or OrderStatus.Cancelled,
            OrderStatus.Processing => status is OrderStatus.Shipped or OrderStatus.ReadyForPickup or OrderStatus.Cancelled,
            OrderStatus.Shipped or OrderStatus.ReadyForPickup => status == OrderStatus.Completed,
            _ => false
        };
        if (!allowed || (status == OrderStatus.Shipped && order.Fulfillment != OrderFulfillment.Delivery) ||
            (status == OrderStatus.ReadyForPickup && order.Fulfillment != OrderFulfillment.Pickup))
            return (true, "Ovaj prelaz statusa nije dozvoljen.");
        if (status == OrderStatus.Cancelled)
        {
            foreach (var item in order.Items)
            {
                var variant = await db.ProductVariants.SingleOrDefaultAsync(x => x.Id == item.ProductVariantId);
                if (variant is not null) variant.SaleStock = checked(variant.SaleStock + item.Quantity);
            }
            order.Status = status;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        else { order.Status = status; await db.SaveChangesAsync(); await tx.CommitAsync(); }
        await NotifyAsync(order);
        return (true, null);
    }

    private async Task NotifyAsync(CustomerOrder order)
    {
        try
        {
            await publisher.PublishAsync(new OrderEvent(Guid.NewGuid().ToString("N"), order.Id, order.UserId,
                (OrderEventStatus)order.Status, (OrderEventFulfillment)order.Fulfillment, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Order {OrderId} was saved but its notification event could not be published", order.Id);
        }
    }

    private static OrderResponse ToResponse(CustomerOrder x) => new(x.Id, x.CreatedAtUtc,
        $"{x.User.FirstName} {x.User.LastName}", x.User.Email, x.Fulfillment, x.Status, x.Address, x.Total,
        x.Items.OrderBy(i => i.Id).Select(i => new OrderItemResponse(i.ProductVariantId, i.ProductName, i.Sku, i.Size, i.UnitPrice, i.Quantity)).ToArray());
}
