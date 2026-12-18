using LeafLine.Models;
using LeafLine.Models.Database;
using LeafLine.Services.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LeafLine.Services;

public sealed record ServiceResult(bool Succeeded, string? Error = null)
{
    public static ServiceResult Ok() => new(true);
    public static ServiceResult Fail(string error) => new(false, error);
}

/// <summary>
/// Cart, checkout, payment completion, stock, and order/delivery status changes.
/// Controllers call this instead of changing orders directly, so the rules live in one place.
/// </summary>
public sealed class OrderService
{
    public const int MaxQuantityPerLine = 99;

    // How many times a cart write is retried after a conflict with another request.
    private const int CartWriteAttempts = 3;

    private readonly ApplicationDbContext _db;
    private readonly ILogger<OrderService> _logger;

    public OrderService(ApplicationDbContext db, ILogger<OrderService> logger)
    {
        _db = db;
        _logger = logger;
    }

    // ---------- Cart ----------

    public Task<List<string>> GetSupportedCitiesAsync() =>
        _db.DeliveryCities.AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => c.Name)
            .ToListAsync();

    public async Task<CartViewModel> BuildCartAsync(string userId)
    {
        var rows = await _db.CartItems.AsNoTracking()
            .Where(i => i.Cart.UserId == userId)
            .Select(i => new
            {
                i.ProductId,
                i.Quantity,
                i.Product.Name,
                i.Product.Type,
                i.Product.Price,
                i.Product.CurrencyCode,
                i.Product.StockQuantity,
                i.Product.IsActive
            })
            .OrderBy(r => r.Name)
            .ToListAsync();

        var lines = rows.Select(r => new CartLine(
                r.ProductId,
                r.Name,
                r.Type,
                r.Price,
                r.CurrencyCode,
                r.Quantity,
                r.StockQuantity,
                LineProblem(r.IsActive, r.StockQuantity, r.Quantity)))
            .ToList();

        return new CartViewModel { Lines = lines };
    }

    public Task<ServiceResult> AddToCartAsync(string userId, Guid productId, int quantity)
        => RunCartWriteAsync(() => AddToCartAsyncOnce(userId, productId, quantity), "AddToCart");

    private async Task<ServiceResult> AddToCartAsyncOnce(string userId, Guid productId, int quantity)
    {
        if (quantity < 1 || quantity > MaxQuantityPerLine)
            return ServiceResult.Fail($"Choose a quantity between 1 and {MaxQuantityPerLine}.");

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);
        if (product is null)
            return ServiceResult.Fail("That product is not available.");

        var limit = Math.Min(product.StockQuantity, MaxQuantityPerLine);
        if (limit == 0)
            return ServiceResult.Fail($"“{product.Name}” is out of stock.");

        var cart = await GetOrCreateCartAsync(userId);
        if (cart is null)
            return ServiceResult.Fail("Your sign-in has expired. Please sign in again.");

        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        var newQuantity = (item?.Quantity ?? 0) + quantity;

        if (newQuantity > limit)
            return ServiceResult.Fail($"You can have at most {limit} of “{product.Name}”. Your cart already has {item?.Quantity ?? 0}.");

        if (item is null)
            cart.Items.Add(new CartItem { ProductId = productId, Quantity = newQuantity });
        else
            item.Quantity = newQuantity;

        cart.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public Task<ServiceResult> UpdateQuantityAsync(string userId, Guid productId, int quantity)
        => RunCartWriteAsync(() => UpdateQuantityAsyncOnce(userId, productId, quantity), "UpdateQuantity");

    private async Task<ServiceResult> UpdateQuantityAsyncOnce(string userId, Guid productId, int quantity)
    {
        // Include the cart: UpdatedAtUtc is written through item.Cart below, and that navigation is null unless loaded.
        var item = await _db.CartItems.Include(i => i.Cart)
            .FirstOrDefaultAsync(i => i.Cart.UserId == userId && i.ProductId == productId);
        if (item is null)
            return ServiceResult.Fail("That item is no longer in your cart.");

        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId);
        if (product is null || !product.IsActive)
            return ServiceResult.Fail("That product is no longer available. Remove it to continue.");

        var limit = Math.Min(product.StockQuantity, MaxQuantityPerLine);
        if (limit == 0)
            return ServiceResult.Fail($"“{product.Name}” is out of stock. Remove it to continue.");
        if (quantity < 1 || quantity > limit)
            return ServiceResult.Fail($"Choose a quantity between 1 and {limit} for “{product.Name}”.");

        item.Quantity = quantity;
        item.Cart.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public Task<ServiceResult> RemoveItemAsync(string userId, Guid productId)
        => RunCartWriteAsync(() => RemoveItemAsyncOnce(userId, productId), "RemoveItem");

    private async Task<ServiceResult> RemoveItemAsyncOnce(string userId, Guid productId)
    {
        var item = await _db.CartItems.FirstOrDefaultAsync(i => i.Cart.UserId == userId && i.ProductId == productId);
        if (item is not null)
        {
            _db.CartItems.Remove(item);
            await _db.SaveChangesAsync();
        }

        return ServiceResult.Ok();
    }

    /// <summary>How many of one product the shopper already has in their cart (0 if none).</summary>
    public Task<int> GetCartQuantityAsync(string userId, Guid productId) =>
        _db.CartItems.AsNoTracking()
            .Where(i => i.Cart.UserId == userId && i.ProductId == productId)
            .Select(i => i.Quantity)
            .FirstOrDefaultAsync();

    /// <summary>Total number of items in the shopper's cart, counting quantities.</summary>
    public async Task<int> GetCartCountAsync(string userId) =>
        await _db.CartItems.AsNoTracking()
            .Where(i => i.Cart.UserId == userId)
            .SumAsync(i => (int?)i.Quantity) ?? 0;

    // ---------- Checkout ----------

    /// <summary>Returns the reasons the cart cannot be checked out with this delivery city. Empty means it can.</summary>
    public static IReadOnlyList<string> ValidateCheckout(CartViewModel cart, string city, IReadOnlyList<string> supportedCities)
    {
        var errors = new List<string>();

        if (cart.Lines.Count == 0)
            errors.Add("Your cart is empty.");

        if (cart.Lines.Any(l => l.IsBlocked))
            errors.Add("Some items in your cart cannot be ordered. Review your cart before checking out.");

        if (cart.Lines.Count > 0 && cart.ContainsPlants && !DeliveryRules.IsSupportedCity(city, supportedCities))
        {
            errors.Add(supportedCities.Count == 0
                ? "Plants cannot be delivered yet because no delivery city is open. Remove the plants to order pots or supplies."
                : $"Plants can only be delivered to: {string.Join(", ", supportedCities)}. Choose one of these cities or remove the plants.");
        }

        return errors;
    }

    /// <summary>Creates an order that is waiting for payment. Stock is not reserved until the payment succeeds.</summary>
    public async Task<Order> CreatePendingOrderAsync(string userId, CheckoutViewModel address, CartViewModel cart)
    {
        var order = new Order
        {
            UserId = userId,
            OrderNumber = NewOrderNumber(),
            Status = OrderStatus.Placed,
            PaymentStatus = PaymentStatus.Pending,
            CurrencyCode = cart.CurrencyCode,
            TotalAmount = cart.Total,
            RecipientName = address.RecipientName.Trim(),
            AddressLine1 = address.AddressLine1.Trim(),
            AddressLine2 = Clean(address.AddressLine2),
            City = address.City.Trim(),
            PostalCode = address.PostalCode.Trim(),
            Country = address.Country.Trim()
        };

        foreach (var line in cart.Lines)
        {
            order.Items.Add(new OrderItem
            {
                ProductId = line.ProductId,
                ProductName = line.Name,
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice,
                LineTotal = line.LineTotal
            });
        }

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        return order;
    }

    public async Task AttachPaymentReferenceAsync(Guid orderId, string providerReference)
    {
        var order = await _db.Orders.FirstAsync(o => o.Id == orderId);
        order.PayPalOrderId = providerReference;
        await _db.SaveChangesAsync();
    }

    public Task<Order?> GetOwnedOrderAsync(string userId, Guid orderId) =>
        _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);

    /// <summary>
    /// Applies the payment result. Safe to call more than once: a repeated return for a paid order does nothing.
    /// On success, stock is reserved, the delivery record is created, and the ordered items leave the cart, all in one transaction.
    /// </summary>
    public async Task<ServiceResult> CompletePaymentAsync(Guid orderId, string userId, PaymentOutcome outcome)
    {
        var order = await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);
        if (order is null)
            return ServiceResult.Fail("We could not find that order.");

        if (order.PaymentStatus == PaymentStatus.Paid)
            return ServiceResult.Ok();

        if (order.PaymentStatus != PaymentStatus.Pending)
            return ServiceResult.Fail("The payment was not completed. Your cart is still saved, so you can try again.");

        if (outcome != PaymentOutcome.Succeeded)
        {
            order.PaymentStatus = outcome == PaymentOutcome.Cancelled ? PaymentStatus.Cancelled : PaymentStatus.Failed;
            order.Status = OrderStatus.Cancelled;
            await _db.SaveChangesAsync();

            return ServiceResult.Fail(outcome == PaymentOutcome.Cancelled
                ? "The payment was cancelled. Your cart is still saved."
                : "The payment was not approved. Your cart is still saved, so you can try again.");
        }

        await using (var tx = await _db.Database.BeginTransactionAsync())
        {
            if (await ReserveStockAsync(order.Items))
            {
                order.PaymentStatus = PaymentStatus.Paid;
                order.Status = OrderStatus.Placed;
                _db.Deliveries.Add(new Delivery { OrderId = order.Id, Status = DeliveryStatus.Preparing });
                await RemoveOrderedItemsFromCartAsync(userId, order.Items);
                await _db.SaveChangesAsync();
                await tx.CommitAsync();
                return ServiceResult.Ok();
            }

            await tx.RollbackAsync();
        }

        // Payment succeeded but the stock has gone. Record the payment, reserve nothing, and leave it for an administrator.
        order.PaymentStatus = PaymentStatus.Paid;
        order.Status = OrderStatus.NeedsReview;
        AddHistory(order.Id, "Order", OrderStatus.Placed.ToString(), OrderStatus.NeedsReview.ToString(),
            "Payment succeeded but stock was no longer available. Needs administrator review.", null);
        await RemoveOrderedItemsFromCartAsync(userId, order.Items);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // ---------- Administration ----------

    public async Task<ServiceResult> ChangeOrderStatusAsync(Guid orderId, OrderStatus target, string adminUserId, string? note)
    {
        var order = await _db.Orders.Include(o => o.Items).Include(o => o.Delivery).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order is null)
            return ServiceResult.Fail("Order not found.");

        var from = order.Status;
        if (!OrderStatusRules.CanChange(from, target))
            return ServiceResult.Fail($"An order cannot move from {from} to {target}.");

        await using var tx = await _db.Database.BeginTransactionAsync();

        if (target == OrderStatus.Cancelled)
        {
            if (order.Delivery is { Status: not (DeliveryStatus.Preparing or DeliveryStatus.Cancelled) })
                return ServiceResult.Fail("This order cannot be cancelled because its delivery has already moved on.");

            // Stock is only taken once payment succeeds, so only give it back when it was taken.
            if (from != OrderStatus.NeedsReview)
                await RestockAsync(order.Items);

            if (order.Delivery is { } delivery && delivery.Status != DeliveryStatus.Cancelled)
            {
                AddHistory(order.Id, "Delivery", delivery.Status.ToString(), DeliveryStatus.Cancelled.ToString(), note, adminUserId);
                delivery.Status = DeliveryStatus.Cancelled;
            }
        }
        else if (from == OrderStatus.NeedsReview && target == OrderStatus.Processing)
        {
            if (!await ReserveStockAsync(order.Items))
                return ServiceResult.Fail("There is not enough stock to process this order. Restock the product or cancel the order.");
        }

        AddHistory(order.Id, "Order", from.ToString(), target.ToString(), note, adminUserId);
        order.Status = target;
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateDeliveryAsync(
        Guid orderId, DeliveryStatus target, string? carrier, string? trackingNumber, string adminUserId, string? note)
    {
        var order = await _db.Orders.Include(o => o.Delivery).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order?.Delivery is null)
            return ServiceResult.Fail("This order has no delivery record yet. Delivery starts once payment is confirmed.");

        if (order.Status == OrderStatus.Cancelled)
            return ServiceResult.Fail("This order is cancelled, so its delivery cannot be updated.");

        var delivery = order.Delivery;
        var from = delivery.Status;
        if (!DeliveryStatusRules.CanChange(from, target))
            return ServiceResult.Fail($"A delivery cannot move from {from} to {target}.");

        if (from != target)
            AddHistory(order.Id, "Delivery", from.ToString(), target.ToString(), note, adminUserId);

        var now = DateTimeOffset.UtcNow;
        delivery.Status = target;
        delivery.Carrier = Clean(carrier);
        delivery.TrackingNumber = Clean(trackingNumber);
        if (target == DeliveryStatus.Shipped) delivery.ShippedAtUtc ??= now;
        if (target == DeliveryStatus.Delivered) delivery.DeliveredAtUtc ??= now;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    /// <summary>
    /// Runs one cart write. When another request changed the same rows at the same time, EF throws
    /// DbUpdateConcurrencyException (a row was deleted) or DbUpdateException (a unique key was inserted twice).
    /// The conflict is logged, the stale tracked state is cleared, and the write is retried from fresh rows.
    /// After the last attempt the shopper is told to try again. The error is not hidden.
    /// </summary>
    private async Task<ServiceResult> RunCartWriteAsync(Func<Task<ServiceResult>> write, string action)
    {
        for (var attempt = 1; attempt <= CartWriteAttempts; attempt++)
        {
            try
            {
                return await write();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Cart {Action} conflicted with another request (attempt {Attempt} of {Max}).",
                    action, attempt, CartWriteAttempts);
                _db.ChangeTracker.Clear();
            }
        }

        return ServiceResult.Fail("Your cart was changed by another request while we were saving. Please try again.");
    }

    // ---------- Helpers ----------

    /// <summary>
    /// Returns the shopper's cart, creating it on first use. Returns null when the user does not exist,
    /// which can happen with a stale login cookie. A cart is never created for a missing user.
    /// </summary>
    private async Task<Cart?> GetOrCreateCartAsync(string userId)
    {
        var cart = await _db.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.UserId == userId);
        if (cart is not null)
            return cart;

        if (!await _db.Users.AnyAsync(u => u.Id == userId))
            return null;

        cart = new Cart { UserId = userId };
        _db.Carts.Add(cart);
        await _db.SaveChangesAsync();
        return cart;
    }

    private static string? LineProblem(bool isActive, int stock, int quantity)
    {
        if (!isActive) return "No longer available. Remove it to continue.";
        if (stock == 0) return "Out of stock. Remove it to continue.";
        if (stock < quantity) return $"Only {stock} in stock. Reduce the quantity to continue.";
        return null;
    }

    /// <summary>Takes stock for each item with a conditional update, so stock can never go below zero. Returns false if any item is short.</summary>
    private async Task<bool> ReserveStockAsync(IEnumerable<OrderItem> items)
    {
        foreach (var item in items)
        {
            var updated = await _db.Products
                .Where(p => p.Id == item.ProductId && p.StockQuantity >= item.Quantity)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity - item.Quantity));

            if (updated == 0)
                return false;
        }

        return true;
    }

    private async Task RestockAsync(IEnumerable<OrderItem> items)
    {
        foreach (var item in items)
        {
            await _db.Products
                .Where(p => p.Id == item.ProductId)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity + item.Quantity));
        }
    }

    private async Task RemoveOrderedItemsFromCartAsync(string userId, IEnumerable<OrderItem> items)
    {
        var productIds = items.Select(i => i.ProductId).ToList();
        var cartItems = await _db.CartItems
            .Where(ci => ci.Cart.UserId == userId && productIds.Contains(ci.ProductId))
            .ToListAsync();

        _db.CartItems.RemoveRange(cartItems);
    }

    private void AddHistory(Guid orderId, string field, string from, string to, string? note, string? userId) =>
        _db.OrderStatusChanges.Add(new OrderStatusChange
        {
            OrderId = orderId,
            Field = field,
            FromStatus = from,
            ToStatus = to,
            Note = Clean(note),
            ChangedByUserId = userId
        });

    private static string NewOrderNumber() =>
        $"LL-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
