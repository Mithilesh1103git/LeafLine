using System.ComponentModel.DataAnnotations;

namespace LeafLine.Models.Database;

/// <summary>Audit record for each order or delivery status change, who made it, and when.</summary>
public class OrderStatusChange
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    /// <summary>Which status changed: "Order" or "Delivery".</summary>
    [Required, StringLength(10)]
    public string Field { get; set; } = "Order";

    [Required, StringLength(40)]
    public string FromStatus { get; set; } = string.Empty;

    [Required, StringLength(40)]
    public string ToStatus { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Note { get; set; }

    /// <summary>The administrator who made the change. Null for system changes.</summary>
    [StringLength(450)]
    public string? ChangedByUserId { get; set; }

    public DateTimeOffset ChangedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
