using LeafLine.Models.Database;
using LeafLine.Services;
using Xunit;

namespace LeafLine.Tests;

public class OrderStatusRulesTests
{
    [Theory]
    [InlineData(OrderStatus.Placed, OrderStatus.Processing)]
    [InlineData(OrderStatus.Placed, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Processing, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Delivered)]
    [InlineData(OrderStatus.NeedsReview, OrderStatus.Processing)]
    public void Allows_the_documented_forward_steps(OrderStatus from, OrderStatus to)
    {
        Assert.True(OrderStatusRules.CanChange(from, to));
    }

    [Theory]
    [InlineData(OrderStatus.Placed, OrderStatus.Delivered)]      // cannot skip shipping
    [InlineData(OrderStatus.Shipped, OrderStatus.Cancelled)]     // cannot cancel once shipped
    [InlineData(OrderStatus.Processing, OrderStatus.Placed)]     // cannot go backwards
    public void Rejects_skipped_or_backward_steps(OrderStatus from, OrderStatus to)
    {
        Assert.False(OrderStatusRules.CanChange(from, to));
    }

    [Theory]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public void Final_statuses_allow_no_further_change(OrderStatus final)
    {
        Assert.Empty(OrderStatusRules.NextStatuses(final));
    }
}

public class DeliveryStatusRulesTests
{
    [Fact]
    public void Keeping_the_current_status_is_always_allowed()
    {
        // Lets an administrator edit the carrier or tracking number without changing the status.
        Assert.True(DeliveryStatusRules.CanChange(DeliveryStatus.Shipped, DeliveryStatus.Shipped));
        Assert.True(DeliveryStatusRules.CanChange(DeliveryStatus.Delivered, DeliveryStatus.Delivered));
    }

    [Theory]
    [InlineData(DeliveryStatus.Preparing, DeliveryStatus.Shipped)]
    [InlineData(DeliveryStatus.Shipped, DeliveryStatus.OutForDelivery)]
    [InlineData(DeliveryStatus.OutForDelivery, DeliveryStatus.Delivered)]
    [InlineData(DeliveryStatus.Failed, DeliveryStatus.Shipped)]  // a failed attempt can be re-sent
    public void Allows_the_documented_delivery_steps(DeliveryStatus from, DeliveryStatus to)
    {
        Assert.True(DeliveryStatusRules.CanChange(from, to));
    }

    [Theory]
    [InlineData(DeliveryStatus.Preparing, DeliveryStatus.Delivered)]
    [InlineData(DeliveryStatus.Delivered, DeliveryStatus.Shipped)]
    [InlineData(DeliveryStatus.Cancelled, DeliveryStatus.Preparing)]
    public void Rejects_invalid_delivery_changes(DeliveryStatus from, DeliveryStatus to)
    {
        Assert.False(DeliveryStatusRules.CanChange(from, to));
    }
}

public class DeliveryRulesTests
{
    private static readonly string[] Supported = ["Bengaluru", "Chennai", "Mumbai"];

    [Fact]
    public void A_listed_city_is_supported()
    {
        Assert.True(DeliveryRules.IsSupportedCity("Mumbai", Supported));
    }

    [Theory]
    [InlineData("mumbai")]
    [InlineData("  MUMBAI  ")]
    public void City_matching_ignores_case_and_surrounding_spaces(string city)
    {
        Assert.True(DeliveryRules.IsSupportedCity(city, Supported));
    }

    [Fact]
    public void An_unlisted_city_is_not_supported()
    {
        Assert.False(DeliveryRules.IsSupportedCity("Kolkata", Supported));
    }

    [Fact]
    public void Nothing_is_supported_when_no_city_is_open()
    {
        Assert.False(DeliveryRules.IsSupportedCity("Mumbai", []));
    }
}
