namespace LeafLine.Models;

public sealed record HelpFaq(string Topic, string Question, string Answer);

/// <summary>
/// Fixed help questions. Every answer comes from the PRD or from how the store already works.
/// No AI, no external service, and no access to order data.
/// </summary>
public static class HelpFaqs
{
    public static IReadOnlyList<HelpFaq> All { get; } =
    [
        new("Delivery", "Where can plants be delivered?",
            "Plants can only be delivered to the cities LeafLine serves. The checkout page lists them before you pay. Pots and supplies can be delivered to any city."),
        new("Delivery", "How do I see my delivery status?",
            "Open My orders from your profile menu, then press Track delivery under the order."),

        new("Payments", "How do I pay?",
            "Payment is taken through PayPal Sandbox. This is a test environment, so no real money is charged."),
        new("Payments", "What happens if my payment fails or is cancelled?",
            "No order is placed, and your cart stays saved so you can try again."),

        new("Plant care", "What care does each plant need?",
            "Each plant page shows its light need, watering guidance, pet safety, whether it suits indoors or outdoors, and its size."),
        new("Plant care", "My plant looks unwell. What should I do?",
            "This help cannot diagnose plants. If you are unsure what is wrong, or the problem is serious, contact the store."),

        new("Order tracking", "Where are my orders?",
            "Open My orders from your profile menu. You will see only your own orders."),
        new("Order tracking", "What do the order and payment statuses mean?",
            "The order status shows where your order is: Placed, Processing, Shipped, Delivered, or Cancelled. The payment status shows whether payment is Pending, Paid, Failed, or Cancelled."),
    ];
}
