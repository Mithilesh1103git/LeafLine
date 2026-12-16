using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using LeafLine.Models.Database;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace LeafLine.Services.Payments;

/// <summary>PayPal REST settings. Keep ClientId and ClientSecret in user secrets or environment variables.</summary>
public sealed class PayPalOptions
{
    public const string SectionName = "PayPal";

    /// <summary>Sandbox by default. Live PayPal is out of scope.</summary>
    public string BaseUrl { get; set; } = "https://api-m.sandbox.paypal.com";

    public string ClientId { get; set; } = string.Empty;

    public string ClientSecret { get; set; } = string.Empty;
}

/// <summary>
/// PayPal Sandbox provider. The server creates the PayPal order from the stored order total, and captures it on return.
/// The browser redirect is never treated as proof of payment: the outcome comes from PayPal's API.
/// </summary>
public sealed class PayPalPaymentProvider : IPaymentProvider
{
    private const int MaxLoggedLength = 4000;

    private readonly HttpClient _http;
    private readonly PayPalOptions _options;
    private readonly ILogger<PayPalPaymentProvider> _logger;

    public PayPalPaymentProvider(HttpClient http, IOptions<PayPalOptions> options, ILogger<PayPalPaymentProvider> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_options.ClientId) && !string.IsNullOrWhiteSpace(_options.ClientSecret);

    public async Task<PaymentStart> StartAsync(Order order, string returnUrl)
    {
        string token;
        try
        {
            token = await GetAccessTokenAsync();
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "PayPal access token request failed.");
            throw new PaymentProviderException("PayPal could not be reached. Please try again later.", ex);
        }

        var body = new
        {
            intent = "CAPTURE",
            purchase_units = new[]
            {
                new
                {
                    reference_id = order.Id.ToString(),
                    custom_id = order.OrderNumber,
                    amount = new { currency_code = order.CurrencyCode, value = FormatAmount(order.TotalAmount) }
                }
            },
            application_context = new
            {
                return_url = returnUrl,
                cancel_url = AppendQuery(returnUrl, "cancelled=true"),
                user_action = "PAY_NOW",
                shipping_preference = "NO_SHIPPING"
            }
        };

        var payload = JsonSerializer.Serialize(body);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl}/v2/checkout/orders")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        // Repeating the same request for the same order returns the same PayPal order, not a second one.
        request.Headers.Add("PayPal-Request-Id", $"create-{order.Id}");

        string responseBody;
        try
        {
            using var response = await _http.SendAsync(request);
            responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                // The request and response bodies hold no credentials. The access token is only in the Authorization header, which is not logged.
                _logger.LogError(
                    "PayPal rejected the create-order request with HTTP {StatusCode}. Request: {Request}. Response: {Response}",
                    (int)response.StatusCode, Truncate(payload), Truncate(responseBody));
                throw new PaymentProviderException("PayPal could not start this payment. Please try again later.");
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "PayPal create-order request could not be sent.");
            throw new PaymentProviderException("PayPal could not be reached. Please try again later.", ex);
        }

        using var json = JsonDocument.Parse(responseBody);
        var paypalOrderId = json.RootElement.GetProperty("id").GetString()!;

        var approveUrl = json.RootElement.GetProperty("links").EnumerateArray()
            .Where(l => l.GetProperty("rel").GetString() is "payer-action" or "approve")
            .Select(l => l.GetProperty("href").GetString())
            .FirstOrDefault();

        if (string.IsNullOrEmpty(approveUrl))
        {
            _logger.LogError("PayPal create-order response had no approval link. Response: {Response}", Truncate(responseBody));
            throw new PaymentProviderException("PayPal could not start this payment. Please try again later.");
        }

        return new PaymentStart(approveUrl, paypalOrderId);
    }

    private static string Truncate(string text) =>
        text.Length <= MaxLoggedLength ? text : text[..MaxLoggedLength] + "…";

    public async Task<PaymentOutcome> CompleteAsync(Order order, IQueryCollection query)
    {
        if (query.ContainsKey("cancelled"))
            return PaymentOutcome.Cancelled;

        if (string.IsNullOrEmpty(order.PayPalOrderId))
            return PaymentOutcome.Failed;

        var token = await GetAccessTokenAsync();
        var paypalOrderId = order.PayPalOrderId;

        using var current = await GetOrderAsync(token, paypalOrderId);
        if (current is null)
            return PaymentOutcome.Failed;

        var status = current.RootElement.GetProperty("status").GetString();

        // Capture only when PayPal says the shopper approved the payment. A repeated return after capture skips this step.
        if (status == "APPROVED")
        {
            using var captured = await CaptureAsync(token, paypalOrderId, order.Id);
            if (captured is null)
                return PaymentOutcome.Failed;

            return IsVerified(captured.RootElement, order) ? PaymentOutcome.Succeeded : PaymentOutcome.Failed;
        }

        if (status == "COMPLETED" && IsVerified(current.RootElement, order))
            return PaymentOutcome.Succeeded;

        return PaymentOutcome.Failed;
    }

    /// <summary>Checks that PayPal's record matches this order: the reference, the amount, the currency, and a completed capture.</summary>
    private static bool IsVerified(JsonElement paypalOrder, Order order)
    {
        if (paypalOrder.GetProperty("status").GetString() != "COMPLETED")
            return false;

        var unit = paypalOrder.GetProperty("purchase_units")[0];
        if (unit.GetProperty("reference_id").GetString() != order.Id.ToString())
            return false;

        if (!unit.TryGetProperty("payments", out var payments) ||
            !payments.TryGetProperty("captures", out var captures) ||
            captures.GetArrayLength() == 0)
            return false;

        var capture = captures[0];
        if (capture.GetProperty("status").GetString() != "COMPLETED")
            return false;

        var amount = capture.GetProperty("amount");
        return amount.GetProperty("currency_code").GetString() == order.CurrencyCode
            && amount.GetProperty("value").GetString() == FormatAmount(order.TotalAmount);
    }

    private async Task<JsonDocument?> GetOrderAsync(string token, string paypalOrderId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{_options.BaseUrl}/v2/checkout/orders/{paypalOrderId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return null;

        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private async Task<JsonDocument?> CaptureAsync(string token, string paypalOrderId, Guid orderId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl}/v2/checkout/orders/{paypalOrderId}/capture")
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("PayPal-Request-Id", $"capture-{orderId}");

        using var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return null;

        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private async Task<string> GetAccessTokenAsync()
    {
        if (string.IsNullOrWhiteSpace(_options.ClientId) || string.IsNullOrWhiteSpace(_options.ClientSecret))
            throw new InvalidOperationException(
                "PayPal is not configured. Set PayPal:ClientId and PayPal:ClientSecret with dotnet user-secrets.");

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl}/v1/oauth2/token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" })
        };
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.ClientId}:{_options.ClientSecret}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

        using var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("access_token").GetString()!;
    }

    private static string FormatAmount(decimal amount) =>
        amount.ToString("0.00", CultureInfo.InvariantCulture);

    private static string AppendQuery(string url, string query) =>
        url.Contains('?') ? $"{url}&{query}" : $"{url}?{query}";
}
