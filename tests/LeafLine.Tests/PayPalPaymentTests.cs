using System.Net;
using System.Text;
using System.Text.Json;
using LeafLine.Models.Database;
using LeafLine.Services.Payments;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Xunit;

namespace LeafLine.Tests;

/// <summary>
/// Tests PayPal result handling with a fake PayPal responder, so no network call or sandbox login is needed.
/// The real sandbox approval page still has to be tried by hand; these tests cover what the app does with each answer.
/// </summary>
public class PayPalPaymentTests
{
    private sealed class FakePayPal : HttpMessageHandler
    {
        public string OrderStatus { get; set; } = "APPROVED";
        public string CaptureStatus { get; set; } = "COMPLETED";
        public string Value { get; set; } = "4.99";
        public string Currency { get; set; } = "USD";
        public string? ReferenceId { get; set; }
        public List<string> Calls { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            Calls.Add($"{request.Method} {path}");

            if (path == "/v1/oauth2/token")
                return Json(new Dictionary<string, object?> { ["access_token"] = "test-token" });

            if (path.EndsWith("/capture", StringComparison.Ordinal))
                return Json(OrderBody(CaptureStatus, withCapture: true));

            if (path.StartsWith("/v2/checkout/orders/", StringComparison.Ordinal))
                return Json(OrderBody(OrderStatus, withCapture: OrderStatus == "COMPLETED"));

            return Json(new Dictionary<string, object?>(), HttpStatusCode.NotFound);
        }

        private Dictionary<string, object?> OrderBody(string status, bool withCapture)
        {
            var unit = new Dictionary<string, object?> { ["reference_id"] = ReferenceId };
            if (withCapture)
            {
                unit["payments"] = new Dictionary<string, object?>
                {
                    ["captures"] = new[]
                    {
                        new Dictionary<string, object?>
                        {
                            ["status"] = CaptureStatus,
                            ["amount"] = new Dictionary<string, object?> { ["currency_code"] = Currency, ["value"] = Value }
                        }
                    }
                };
            }
            return new Dictionary<string, object?> { ["status"] = status, ["purchase_units"] = new[] { unit } };
        }

        private static Task<HttpResponseMessage> Json(object body, HttpStatusCode code = HttpStatusCode.OK) =>
            Task.FromResult(new HttpResponseMessage(code)
            {
                Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
            });
    }

    private static (PayPalPaymentProvider provider, FakePayPal fake) Create()
    {
        var fake = new FakePayPal();
        var http = new HttpClient(fake) { BaseAddress = new Uri("https://paypal.test") };
        var options = Options.Create(new PayPalOptions
        {
            BaseUrl = "https://paypal.test",
            ClientId = "test-client",
            ClientSecret = "test-secret"
        });
        return (new PayPalPaymentProvider(http, options, NullLogger<PayPalPaymentProvider>.Instance), fake);
    }

    private static Order NewOrder() => new()
    {
        Id = Guid.NewGuid(),
        PayPalOrderId = "PAYID-TEST-1",
        TotalAmount = 4.99m,
        CurrencyCode = "USD"
    };

    private static QueryCollection EmptyQuery() => new();

    [Fact]
    public async Task Approved_and_captured_payment_with_matching_amount_succeeds()
    {
        var (provider, fake) = Create();
        var order = NewOrder();
        fake.ReferenceId = order.Id.ToString();

        var outcome = await provider.CompleteAsync(order, EmptyQuery());

        Assert.Equal(PaymentOutcome.Succeeded, outcome);
        Assert.Contains(fake.Calls, c => c.StartsWith("POST ") && c.EndsWith("/capture", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Cancelled_return_is_reported_as_cancelled_without_calling_paypal()
    {
        var (provider, fake) = Create();
        var query = new QueryCollection(new Dictionary<string, StringValues> { ["cancelled"] = "true" });

        var outcome = await provider.CompleteAsync(NewOrder(), query);

        Assert.Equal(PaymentOutcome.Cancelled, outcome);
        Assert.Empty(fake.Calls);
    }

    [Fact]
    public async Task Declined_capture_is_reported_as_failed()
    {
        var (provider, fake) = Create();
        var order = NewOrder();
        fake.ReferenceId = order.Id.ToString();
        fake.CaptureStatus = "DECLINED";

        var outcome = await provider.CompleteAsync(order, EmptyQuery());

        Assert.Equal(PaymentOutcome.Failed, outcome);
    }

    [Fact]
    public async Task Order_that_was_never_approved_is_failed_and_not_captured()
    {
        var (provider, fake) = Create();
        var order = NewOrder();
        fake.ReferenceId = order.Id.ToString();
        fake.OrderStatus = "CREATED";

        var outcome = await provider.CompleteAsync(order, EmptyQuery());

        Assert.Equal(PaymentOutcome.Failed, outcome);
        Assert.DoesNotContain(fake.Calls, c => c.EndsWith("/capture", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Captured_amount_that_differs_from_the_order_total_is_rejected()
    {
        var (provider, fake) = Create();
        var order = NewOrder();
        fake.ReferenceId = order.Id.ToString();
        fake.Value = "1.00";

        var outcome = await provider.CompleteAsync(order, EmptyQuery());

        Assert.Equal(PaymentOutcome.Failed, outcome);
    }

    [Fact]
    public async Task Capture_for_a_different_order_reference_is_rejected()
    {
        var (provider, fake) = Create();
        fake.ReferenceId = Guid.NewGuid().ToString();

        var outcome = await provider.CompleteAsync(NewOrder(), EmptyQuery());

        Assert.Equal(PaymentOutcome.Failed, outcome);
    }

    [Fact]
    public async Task Order_without_a_PayPal_reference_fails_without_calling_paypal()
    {
        var (provider, fake) = Create();
        var order = NewOrder();
        order.PayPalOrderId = null;

        var outcome = await provider.CompleteAsync(order, EmptyQuery());

        Assert.Equal(PaymentOutcome.Failed, outcome);
        Assert.Empty(fake.Calls);
    }
}
