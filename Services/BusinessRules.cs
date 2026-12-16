using LeafLine.Models.Database;

namespace LeafLine.Services;

/// <summary>Allowed order status changes. Delivered and Cancelled are final.</summary>
public static class OrderStatusRules
{
    private static readonly IReadOnlyDictionary<OrderStatus, OrderStatus[]> Transitions =
        new Dictionary<OrderStatus, OrderStatus[]>
        {
            [OrderStatus.Placed] = [OrderStatus.Processing, OrderStatus.Cancelled],
            [OrderStatus.NeedsReview] = [OrderStatus.Processing, OrderStatus.Cancelled],
            [OrderStatus.Processing] = [OrderStatus.Shipped, OrderStatus.Cancelled],
            [OrderStatus.Shipped] = [OrderStatus.Delivered],
            [OrderStatus.Delivered] = [],
            [OrderStatus.Cancelled] = [],
        };

    public static IReadOnlyList<OrderStatus> NextStatuses(OrderStatus current) =>
        Transitions.TryGetValue(current, out var next) ? next : Array.Empty<OrderStatus>();

    public static bool CanChange(OrderStatus from, OrderStatus to) => NextStatuses(from).Contains(to);
}

/// <summary>Allowed delivery status changes. Keeping the current status is always allowed, so tracking details can be edited.</summary>
public static class DeliveryStatusRules
{
    private static readonly IReadOnlyDictionary<DeliveryStatus, DeliveryStatus[]> Transitions =
        new Dictionary<DeliveryStatus, DeliveryStatus[]>
        {
            [DeliveryStatus.Preparing] = [DeliveryStatus.Shipped, DeliveryStatus.Cancelled],
            [DeliveryStatus.Shipped] = [DeliveryStatus.OutForDelivery, DeliveryStatus.Delivered, DeliveryStatus.Failed],
            [DeliveryStatus.OutForDelivery] = [DeliveryStatus.Delivered, DeliveryStatus.Failed],
            [DeliveryStatus.Failed] = [DeliveryStatus.Shipped, DeliveryStatus.Cancelled],
            [DeliveryStatus.Delivered] = [],
            [DeliveryStatus.Cancelled] = [],
        };

    public static IReadOnlyList<DeliveryStatus> NextStatuses(DeliveryStatus current) =>
        Transitions.TryGetValue(current, out var next) ? next : Array.Empty<DeliveryStatus>();

    public static bool CanChange(DeliveryStatus from, DeliveryStatus to) =>
        from == to || NextStatuses(from).Contains(to);
}

/// <summary>Delivery eligibility. Used at cart review and at checkout so both apply the same rule.</summary>
public static class DeliveryRules
{
    /// <summary>Plants may only be delivered to an active delivery city. Matching ignores case and surrounding spaces.</summary>
    public static bool IsSupportedCity(string city, IEnumerable<string> supportedCities) =>
        supportedCities.Any(c => string.Equals(c, (city ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase));
}
