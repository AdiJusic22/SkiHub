namespace SkiHub.Contracts;

public enum OrderEventStatus { Received = 1, Processing = 2, Shipped = 3, ReadyForPickup = 4, Completed = 5, Cancelled = 6 }
public enum OrderEventFulfillment { Delivery = 1, Pickup = 2 }

public sealed record OrderEvent(
    string EventId,
    int OrderId,
    int UserId,
    OrderEventStatus Status,
    OrderEventFulfillment Fulfillment,
    DateTime OccurredAtUtc);
