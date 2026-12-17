using LeafLine.Models.Database;
using LeafLine.Services.Payments;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Xunit;

namespace LeafLine.Tests;

public class SimulatedPaymentProviderTests
{
    private static IQueryCollection Outcome(string value) =>
        new QueryCollection(new Dictionary<string, StringValues> { ["outcome"] = value });

    [Theory]
    [InlineData("approved", PaymentOutcome.Succeeded)]
    [InlineData("cancelled", PaymentOutcome.Cancelled)]
    [InlineData("declined", PaymentOutcome.Failed)]
    [InlineData("anything-else", PaymentOutcome.Failed)]
    public async Task Maps_the_return_outcome_to_a_payment_result(string outcome, PaymentOutcome expected)
    {
        var provider = new SimulatedPaymentProvider();

        var result = await provider.CompleteAsync(new Order(), Outcome(outcome));

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task A_missing_outcome_is_treated_as_a_failure()
    {
        var provider = new SimulatedPaymentProvider();

        var result = await provider.CompleteAsync(new Order(), new QueryCollection());

        Assert.Equal(PaymentOutcome.Failed, result);
    }

    [Fact]
    public async Task Start_sends_the_shopper_to_the_demo_payment_page_for_that_order()
    {
        var provider = new SimulatedPaymentProvider();
        var order = new Order();

        var start = await provider.StartAsync(order, "https://example.test/return");

        Assert.Equal($"/Purchase/SimulatedPayment/{order.Id}", start.RedirectUrl);
        Assert.StartsWith("SIM-", start.ProviderReference);
    }
}
