using System.ComponentModel.DataAnnotations;

namespace LeafLine.Models.Database;

public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    [Required, StringLength(40)]
    public string OrderNumber { get; set; } = string.Empty;

    public OrderStatus Status { get; set; } = OrderStatus.Placed;

    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

    [Range(0.01, 999999.99)]
    public decimal TotalAmount { get; set; }

    [Required, StringLength(3)]
    public string CurrencyCode { get; set; } = "USD";

    // Address snapshot, retained even if the shopper later changes their profile.
    [Required, StringLength(120)]
    public string RecipientName { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string AddressLine1 { get; set; } = string.Empty;

    [StringLength(200)]
    public string? AddressLine2 { get; set; }

    [Required, StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string PostalCode { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Country { get; set; } = string.Empty;

    [StringLength(100)]
    public string? PayPalOrderId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

    public Delivery? Delivery { get; set; }
}

public class OrderItem
{
    // No initializer: see CartItem.Id. Order items are added through Order.Items, so a pre-assigned key would make EF issue an UPDATE instead of an INSERT.
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    // Purchase-time snapshot: later catalog edits won't change the order record.
    [Required, StringLength(160)]
    public string ProductName { get; set; } = string.Empty;

    [Range(1, 99)]
    public int Quantity { get; set; }

    [Range(0.01, 999999.99)]
    public decimal UnitPrice { get; set; }

    [Range(0.01, 999999.99)]
    public decimal LineTotal { get; set; }
}

public enum OrderStatus
{
    Placed,
    Processing,
    Shipped,
    Delivered,
    Cancelled,
    // Payment succeeded but stock had run out. An administrator must restock or cancel.
    NeedsReview
}

public enum PaymentStatus
{
    Pending,
    Paid,
    Failed,
    Cancelled,
    Refunded
}