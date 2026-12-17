using LeafLine.Models;
using LeafLine.Models.Database;
using LeafLine.Services;
using Xunit;

namespace LeafLine.Tests;

public class CheckoutValidationTests
{
    private static readonly string[] OpenCities = ["Bengaluru", "Chennai", "Mumbai"];

    private static CartLine Line(ProductType type, int quantity = 1, int stock = 10, bool active = true) =>
        new(
            ProductId: Guid.NewGuid(),
            Name: type.ToString(),
            Type: type,
            UnitPrice: 10m,
            CurrencyCode: "USD",
            Quantity: quantity,
            StockQuantity: stock,
            Problem: !active ? "No longer available." : quantity > stock ? "Only a few in stock." : null);

    private static CartViewModel Cart(params CartLine[] lines) => new() { Lines = lines };

    [Fact]
    public void An_empty_cart_cannot_be_checked_out()
    {
        var errors = OrderService.ValidateCheckout(Cart(), "Mumbai", OpenCities);

        Assert.Contains("Your cart is empty.", errors);
    }

    [Fact]
    public void A_plant_cannot_be_sent_to_a_city_that_is_not_listed()
    {
        var errors = OrderService.ValidateCheckout(Cart(Line(ProductType.Plant)), "Kolkata", OpenCities);

        Assert.Single(errors);
        Assert.Contains("Plants can only be delivered to", errors[0]);
    }

    [Fact]
    public void A_plant_can_be_sent_to_a_listed_city()
    {
        var errors = OrderService.ValidateCheckout(Cart(Line(ProductType.Plant)), "chennai", OpenCities);

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData(ProductType.Pot)]
    [InlineData(ProductType.Supply)]
    public void Pots_and_supplies_can_be_sent_anywhere(ProductType type)
    {
        var errors = OrderService.ValidateCheckout(Cart(Line(type)), "Kolkata", OpenCities);

        Assert.Empty(errors);
    }

    [Fact]
    public void A_mixed_cart_is_held_to_the_plant_city_rule()
    {
        var cart = Cart(Line(ProductType.Pot), Line(ProductType.Plant));

        var errors = OrderService.ValidateCheckout(cart, "Kolkata", OpenCities);

        Assert.Single(errors);
        Assert.Contains("Plants can only be delivered to", errors[0]);
    }

    [Fact]
    public void A_cart_with_an_item_that_cannot_be_ordered_is_blocked()
    {
        var cart = Cart(Line(ProductType.Pot, quantity: 5, stock: 2));

        var errors = OrderService.ValidateCheckout(cart, "Mumbai", OpenCities);

        Assert.Contains(errors, e => e.Contains("cannot be ordered"));
    }

    [Fact]
    public void Plants_cannot_be_delivered_when_no_city_is_open()
    {
        var errors = OrderService.ValidateCheckout(Cart(Line(ProductType.Plant)), "Mumbai", []);

        Assert.Contains(errors, e => e.Contains("no delivery city is open"));
    }
}
