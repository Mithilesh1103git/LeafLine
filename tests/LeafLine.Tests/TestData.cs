using LeafLine.Models;
using LeafLine.Models.Database;
using LeafLine.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace LeafLine.Tests;

/// <summary>Creates users and products for a test. Each test creates its own rows, so tests do not depend on each other.</summary>
public static class TestData
{
    public const string Password = "Test-Passw0rd!";

    public static async Task<string> CreateUserAsync(IServiceProvider services, string role = AppRoles.Shopper)
    {
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var email = $"test-{Guid.NewGuid():N}@example.test";
        var user = new ApplicationUser
        {
            UserName = email, Email = email, EmailID = email, EmailConfirmed = true,
            FirstName = "Test", LastName = "User", Name = "Test User", DisplayName = "Test"
        };
        var created = await users.CreateAsync(user, Password);
        if (!created.Succeeded)
            throw new InvalidOperationException(string.Join("; ", created.Errors.Select(e => e.Description)));
        await users.AddToRoleAsync(user, role);
        return user.Id;
    }

    public static async Task<Guid> CreateProductAsync(IServiceProvider services, int stock, decimal price = 2.00m)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var product = new Product
        {
            Name = $"Test pot {Guid.NewGuid():N}",
            Type = ProductType.Pot,
            Price = price,
            CurrencyCode = "USD",
            StockQuantity = stock,
            IsActive = true
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product.Id;
    }

    public static CheckoutViewModel Address() => new()
    {
        RecipientName = "Test Recipient",
        AddressLine1 = "1 Test Street",
        City = "Mumbai",
        PostalCode = "400001",
        Country = "India"
    };
}
