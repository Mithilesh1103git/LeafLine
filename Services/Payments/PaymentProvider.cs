using LeafLine.Models.Database;
using Microsoft.AspNetCore.Http;

namespace LeafLine.Services.Payments;

public enum PaymentOutcome
{
    Succeeded,
    Failed,
    Cancelled
}

/// <summary>
/// The provider could not start a payment. The message is safe to show the shopper; details are logged by the provider.
/// </summary>
public sealed class PaymentProviderException : Exception
{
    public PaymentProviderException(string userMessage) : base(userMessage) { }

    public PaymentProviderException(string userMessage, Exception inner) : base(userMessage, inner) { }
}

/// <summary>Where to send the shopper to pay, and the provider's reference for the payment.</summary>
public sealed record PaymentStart(string RedirectUrl, string ProviderReference);

/// <summary>
/// Payment integration boundary. The simulated provider serves the demo. The PayPal Sandbox provider
/// will implement this interface with server-side create and capture calls.
/// </summary>
public interface IPaymentProvider
{
    /// <summary>False when the provider lacks the settings it needs. Checkout checks this before creating an order.</summary>
    bool IsConfigured { get; }

    Task<PaymentStart> StartAsync(Order order, string returnUrl);

    /// <summary>Called when the shopper returns from the payment page.</summary>
    Task<PaymentOutcome> CompleteAsync(Order order, IQueryCollection query);
}

/// <summary>
/// Demo provider. The shopper approves, declines, or cancels on a LeafLine page that stands in for PayPal.
/// It trusts the outcome in the return query string, so it must be replaced before any real payment.
/// </summary>
public sealed class SimulatedPaymentProvider : IPaymentProvider
{
    public bool IsConfigured => true;

    public Task<PaymentStart> StartAsync(Order order, string returnUrl)
    {
        var reference = $"SIM-{Guid.NewGuid():N}";
        var redirect = $"/Purchase/SimulatedPayment/{order.Id}";
        return Task.FromResult(new PaymentStart(redirect, reference));
    }

    public Task<PaymentOutcome> CompleteAsync(Order order, IQueryCollection query)
    {
        var outcome = query["outcome"].ToString() switch
        {
            "approved" => PaymentOutcome.Succeeded,
            "cancelled" => PaymentOutcome.Cancelled,
            _ => PaymentOutcome.Failed
        };

        return Task.FromResult(outcome);
    }
}
