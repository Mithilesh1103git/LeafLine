using System.ComponentModel.DataAnnotations;

namespace LeafLine.Models.Database;

public class Delivery
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public DeliveryStatus Status { get; set; } = DeliveryStatus.Preparing;

    [StringLength(100)]
    public string? Carrier { get; set; }

    [StringLength(100)]
    public string? TrackingNumber { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? ShippedAtUtc { get; set; }

    public DateTimeOffset? DeliveredAtUtc { get; set; }
}

public enum DeliveryStatus
{
    Preparing,
    Shipped,
    OutForDelivery,
    Delivered,
    Failed,
    Cancelled
}