using System.Net;
using LeafLine.Models;
using LeafLine.Models.Database;
using LeafLine.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LeafLine.Tests;

/// <summary>
/// Who may open which page. Requests run against the real app with a PostgreSQL test database.
/// A request signed in as a user is made with the X-Test-User header (and X-Test-Role for admins).
/// </summary>
[Collection("Database")]
public class AuthorizationTests
{
    private readonly DatabaseFixture _fixture;

    public AuthorizationTests(DatabaseFixture fixture) => _fixture = fixture;

    private TestApp App => _fixture.App!;

    private HttpClient Client() => App.CreateClient(new WebApplicationFactoryClientOptions
    {
        // Redirects are asserted on, so they are not followed. HTTPS is used so the HTTPS redirect does not interfere.
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    });

    private static HttpRequestMessage Get(string path, string? userId = null, string? role = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (userId is not null)
            request.Headers.Add("X-Test-User", userId);
        if (role is not null)
            request.Headers.Add("X-Test-Role", role);
        return request;
    }

    private static void AssertRedirectTo(HttpResponseMessage response, string pathStart)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location ?? throw new InvalidOperationException("no redirect location");
        var path = location.IsAbsoluteUri ? location.AbsolutePath : location.OriginalString;
        Assert.StartsWith(pathStart, path, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Creates a pending order for the user, so its details page has something to show.</summary>
    private async Task<Guid> CreateOrderAsync(string userId)
    {
        using var scope = App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var productId = await TestData.CreateProductAsync(scope.ServiceProvider, stock: 5);

        var orders = scope.ServiceProvider.GetRequiredService<OrderService>();
        var added = await orders.AddToCartAsync(userId, productId, 1);
        Assert.True(added.Succeeded, added.Error);

        var cart = await orders.BuildCartAsync(userId);
        var order = await orders.CreatePendingOrderAsync(userId, TestData.Address(), cart);
        return order.Id;
    }

    [SkippableFact]
    public async Task Anonymous_visitor_is_sent_to_sign_in_for_admin_pages()
    {
        Skip.If(_fixture.App is null, DatabaseFixture.SkipReason);
        using var client = Client();

        var response = await client.SendAsync(Get("/Admin"));

        AssertRedirectTo(response, "/Auth/UserLogin");
    }

    [SkippableFact]
    public async Task Anonymous_visitor_is_sent_to_sign_in_for_the_cart()
    {
        Skip.If(_fixture.App is null, DatabaseFixture.SkipReason);
        using var client = Client();

        var response = await client.SendAsync(Get("/Purchase/Cart"));

        AssertRedirectTo(response, "/Auth/UserLogin");
    }

    [SkippableFact]
    public async Task Shopper_cannot_open_admin_pages()
    {
        Skip.If(_fixture.App is null, DatabaseFixture.SkipReason);
        using var setup = App.Services.CreateScope();
        var shopperId = await TestData.CreateUserAsync(setup.ServiceProvider);
        using var client = Client();

        var dashboard = await client.SendAsync(Get("/Admin", shopperId));
        var orders = await client.SendAsync(Get("/Admin/Orders", shopperId));

        AssertRedirectTo(dashboard, "/Home/Index");
        AssertRedirectTo(orders, "/Home/Index");
    }

    [SkippableFact]
    public async Task Admin_can_open_admin_pages()
    {
        Skip.If(_fixture.App is null, DatabaseFixture.SkipReason);
        using var setup = App.Services.CreateScope();
        var adminId = await TestData.CreateUserAsync(setup.ServiceProvider, AppRoles.Admin);
        using var client = Client();

        var response = await client.SendAsync(Get("/Admin", adminId, AppRoles.Admin));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [SkippableFact]
    public async Task Shopper_can_open_their_own_order()
    {
        Skip.If(_fixture.App is null, DatabaseFixture.SkipReason);
        using var setup = App.Services.CreateScope();
        var ownerId = await TestData.CreateUserAsync(setup.ServiceProvider);
        var orderId = await CreateOrderAsync(ownerId);
        using var client = Client();

        var response = await client.SendAsync(Get($"/Order/OrderInfo/{orderId}", ownerId));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [SkippableFact]
    public async Task Shopper_cannot_open_another_shoppers_order_by_changing_the_id()
    {
        Skip.If(_fixture.App is null, DatabaseFixture.SkipReason);
        using var setup = App.Services.CreateScope();
        var ownerId = await TestData.CreateUserAsync(setup.ServiceProvider);
        var otherId = await TestData.CreateUserAsync(setup.ServiceProvider);
        var orderId = await CreateOrderAsync(ownerId);
        using var client = Client();

        var details = await client.SendAsync(Get($"/Order/OrderInfo/{orderId}", otherId));
        var delivery = await client.SendAsync(Get($"/Order/DeliveryInfo/{orderId}", otherId));

        Assert.Equal(HttpStatusCode.NotFound, details.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delivery.StatusCode);
    }

    [SkippableFact]
    public async Task Admin_is_not_shown_other_shoppers_orders_through_the_shopper_pages()
    {
        Skip.If(_fixture.App is null, DatabaseFixture.SkipReason);
        using var setup = App.Services.CreateScope();
        var ownerId = await TestData.CreateUserAsync(setup.ServiceProvider);
        var adminId = await TestData.CreateUserAsync(setup.ServiceProvider, AppRoles.Admin);
        var orderId = await CreateOrderAsync(ownerId);
        using var client = Client();

        // Admins manage orders on the admin pages. The shopper order pages stay limited to the owner.
        var response = await client.SendAsync(Get($"/Order/OrderInfo/{orderId}", adminId, AppRoles.Admin));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
