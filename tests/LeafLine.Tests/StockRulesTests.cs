using LeafLine.Models;
using LeafLine.Models.Database;
using LeafLine.Services;
using LeafLine.Services.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LeafLine.Tests;

/// <summary>Stock decrement and restock rules, run against the real order service and a PostgreSQL test database.</summary>
[Collection("Database")]
public class StockRulesTests
{
    private readonly DatabaseFixture _fixture;

    public StockRulesTests(DatabaseFixture fixture) => _fixture = fixture;

    private TestApp App => _fixture.App!;

    private async Task<int> StockOfAsync(Guid productId)
    {
        using var scope = App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Products.AsNoTracking().Where(p => p.Id == productId).Select(p => p.StockQuantity).SingleAsync();
    }

    /// <summary>Adds the product to the user's cart and creates a pending order for it.</summary>
    private async Task<Order> PlaceOrderAsync(string userId, Guid productId, int quantity)
    {
        using var scope = App.Services.CreateScope();
        var orders = scope.ServiceProvider.GetRequiredService<OrderService>();

        var added = await orders.AddToCartAsync(userId, productId, quantity);
        Assert.True(added.Succeeded, added.Error);

        var cart = await orders.BuildCartAsync(userId);
        return await orders.CreatePendingOrderAsync(userId, TestData.Address(), cart);
    }

    private async Task<ServiceResult> PayAsync(Order order, string userId, PaymentOutcome outcome)
    {
        using var scope = App.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<OrderService>()
            .CompletePaymentAsync(order.Id, userId, outcome);
    }

    [SkippableFact]
    public async Task Successful_payment_takes_the_ordered_quantity_from_stock()
    {
        Skip.If(_fixture.App is null, DatabaseFixture.SkipReason);
        using var setup = App.Services.CreateScope();
        var userId = await TestData.CreateUserAsync(setup.ServiceProvider);
        var productId = await TestData.CreateProductAsync(setup.ServiceProvider, stock: 5);

        var order = await PlaceOrderAsync(userId, productId, 2);
        var result = await PayAsync(order, userId, PaymentOutcome.Succeeded);

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal(3, await StockOfAsync(productId));

        using var check = App.Services.CreateScope();
        var db = check.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var saved = await db.Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id);
        Assert.Equal(PaymentStatus.Paid, saved.PaymentStatus);
        Assert.Equal(OrderStatus.Placed, saved.Status);
        Assert.True(await db.Deliveries.AnyAsync(d => d.OrderId == order.Id && d.Status == DeliveryStatus.Preparing));
        Assert.False(await db.CartItems.AnyAsync(i => i.Cart.UserId == userId), "ordered items leave the cart");
    }

    [SkippableFact]
    public async Task Cancelled_payment_leaves_stock_and_cart_unchanged()
    {
        Skip.If(_fixture.App is null, DatabaseFixture.SkipReason);
        using var setup = App.Services.CreateScope();
        var userId = await TestData.CreateUserAsync(setup.ServiceProvider);
        var productId = await TestData.CreateProductAsync(setup.ServiceProvider, stock: 5);

        var order = await PlaceOrderAsync(userId, productId, 2);
        var result = await PayAsync(order, userId, PaymentOutcome.Cancelled);

        Assert.False(result.Succeeded);
        Assert.Equal(5, await StockOfAsync(productId));

        using var check = App.Services.CreateScope();
        var db = check.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var saved = await db.Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id);
        Assert.Equal(PaymentStatus.Cancelled, saved.PaymentStatus);
        Assert.Equal(OrderStatus.Cancelled, saved.Status);
        Assert.False(await db.Deliveries.AnyAsync(d => d.OrderId == order.Id));
        Assert.True(await db.CartItems.AnyAsync(i => i.Cart.UserId == userId), "the cart stays so the shopper can retry");
    }

    [SkippableFact]
    public async Task Failed_payment_leaves_stock_unchanged()
    {
        Skip.If(_fixture.App is null, DatabaseFixture.SkipReason);
        using var setup = App.Services.CreateScope();
        var userId = await TestData.CreateUserAsync(setup.ServiceProvider);
        var productId = await TestData.CreateProductAsync(setup.ServiceProvider, stock: 5);

        var order = await PlaceOrderAsync(userId, productId, 2);
        var result = await PayAsync(order, userId, PaymentOutcome.Failed);

        Assert.False(result.Succeeded);
        Assert.Equal(5, await StockOfAsync(productId));

        using var check = App.Services.CreateScope();
        var saved = await check.ServiceProvider.GetRequiredService<ApplicationDbContext>()
            .Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id);
        Assert.Equal(PaymentStatus.Failed, saved.PaymentStatus);
    }

    [SkippableFact]
    public async Task Repeated_success_return_takes_stock_only_once()
    {
        Skip.If(_fixture.App is null, DatabaseFixture.SkipReason);
        using var setup = App.Services.CreateScope();
        var userId = await TestData.CreateUserAsync(setup.ServiceProvider);
        var productId = await TestData.CreateProductAsync(setup.ServiceProvider, stock: 5);

        var order = await PlaceOrderAsync(userId, productId, 2);
        var first = await PayAsync(order, userId, PaymentOutcome.Succeeded);
        var second = await PayAsync(order, userId, PaymentOutcome.Succeeded);

        Assert.True(first.Succeeded, first.Error);
        Assert.True(second.Succeeded, second.Error);
        Assert.Equal(3, await StockOfAsync(productId));
    }

    [SkippableFact]
    public async Task Stock_sold_out_before_payment_goes_to_review_and_never_goes_negative()
    {
        Skip.If(_fixture.App is null, DatabaseFixture.SkipReason);
        using var setup = App.Services.CreateScope();
        var userId = await TestData.CreateUserAsync(setup.ServiceProvider);
        var productId = await TestData.CreateProductAsync(setup.ServiceProvider, stock: 2);

        var order = await PlaceOrderAsync(userId, productId, 2);

        // Another shopper buys the last units while this payment is in progress.
        using (var scope = App.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await db.Products.Where(p => p.Id == productId).ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, 0));
        }

        var result = await PayAsync(order, userId, PaymentOutcome.Succeeded);

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal(0, await StockOfAsync(productId));

        using var check = App.Services.CreateScope();
        var saved = await check.ServiceProvider.GetRequiredService<ApplicationDbContext>()
            .Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id);
        Assert.Equal(PaymentStatus.Paid, saved.PaymentStatus);
        Assert.Equal(OrderStatus.NeedsReview, saved.Status);
    }

    [SkippableFact]
    public async Task Shopper_cannot_add_more_than_the_stock_available()
    {
        Skip.If(_fixture.App is null, DatabaseFixture.SkipReason);
        using var setup = App.Services.CreateScope();
        var userId = await TestData.CreateUserAsync(setup.ServiceProvider);
        var productId = await TestData.CreateProductAsync(setup.ServiceProvider, stock: 1);

        using var scope = App.Services.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<OrderService>().AddToCartAsync(userId, productId, 2);

        Assert.False(result.Succeeded);
        Assert.Equal(1, await StockOfAsync(productId));
    }

    [SkippableFact]
    public async Task Cancelling_a_paid_order_gives_its_stock_back()
    {
        Skip.If(_fixture.App is null, DatabaseFixture.SkipReason);
        using var setup = App.Services.CreateScope();
        var userId = await TestData.CreateUserAsync(setup.ServiceProvider);
        var adminId = await TestData.CreateUserAsync(setup.ServiceProvider, AppRoles.Admin);
        var productId = await TestData.CreateProductAsync(setup.ServiceProvider, stock: 5);

        var order = await PlaceOrderAsync(userId, productId, 2);
        await PayAsync(order, userId, PaymentOutcome.Succeeded);
        Assert.Equal(3, await StockOfAsync(productId));

        using (var scope = App.Services.CreateScope())
        {
            var result = await scope.ServiceProvider.GetRequiredService<OrderService>()
                .ChangeOrderStatusAsync(order.Id, OrderStatus.Cancelled, adminId, "test cancel");
            Assert.True(result.Succeeded, result.Error);
        }

        Assert.Equal(5, await StockOfAsync(productId));
    }

    [SkippableFact]
    public async Task Cancelling_an_order_waiting_for_review_does_not_restock_what_was_never_taken()
    {
        Skip.If(_fixture.App is null, DatabaseFixture.SkipReason);
        using var setup = App.Services.CreateScope();
        var userId = await TestData.CreateUserAsync(setup.ServiceProvider);
        var adminId = await TestData.CreateUserAsync(setup.ServiceProvider, AppRoles.Admin);
        var productId = await TestData.CreateProductAsync(setup.ServiceProvider, stock: 2);

        var order = await PlaceOrderAsync(userId, productId, 2);
        using (var scope = App.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await db.Products.Where(p => p.Id == productId).ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, 0));
        }
        await PayAsync(order, userId, PaymentOutcome.Succeeded);

        using (var scope = App.Services.CreateScope())
        {
            var result = await scope.ServiceProvider.GetRequiredService<OrderService>()
                .ChangeOrderStatusAsync(order.Id, OrderStatus.Cancelled, adminId, "test cancel");
            Assert.True(result.Succeeded, result.Error);
        }

        Assert.Equal(0, await StockOfAsync(productId));
    }
}
