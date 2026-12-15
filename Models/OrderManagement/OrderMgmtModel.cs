using LeafLine.Models.Database;

namespace LeafLine.Models;

public sealed class DeliveryInfoViewModel
{
    public Order Order { get; init; } = null!;
    public IReadOnlyList<OrderStatusChange> History { get; init; } = [];
}
