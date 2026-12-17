using System.Security.Claims;
using LeafLine.Models;
using LeafLine.Models.Database;
using LeafLine.Services;
using LeafLine.Services.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LeafLine.Controllers;

/// <summary>Cart, checkout, and payment. Every action requires sign-in. Views live in Views/PurchaseManagement.</summary>
[Authorize]
public class PurchaseController : Controller
{
    private const string ViewFolder = "~/Views/PurchaseManagement/";

    private readonly OrderService _orders;
    private readonly IPaymentProvider _payments;
    private readonly UserManager<ApplicationUser> _userManager;

    public PurchaseController(OrderService orders, IPaymentProvider payments, UserManager<ApplicationUser> userManager)
    {
        _orders = orders;
        _payments = payments;
        _userManager = userManager;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Cart()
    {
        ViewData["Title"] = "Your cart | LeafLine";
        return View(ViewFolder + "Cart.cshtml", await _orders.BuildCartAsync(UserId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToCart(Guid productId, int quantity = 1, string? returnUrl = null)
    {
        var result = await _orders.AddToCartAsync(UserId, productId, quantity);

        // The shop and product pages call this in the background (cart.js) so the shopper keeps their scroll position.
        if (IsJsonRequest())
        {
            return Json(new
            {
                success = result.Succeeded,
                message = result.Succeeded
                    ? "Added to your cart. Keep shopping, or open your cart when you are ready."
                    : result.Error,
                productId,
                quantityInCart = await _orders.GetCartQuantityAsync(UserId, productId),
                cartCount = await _orders.GetCartCountAsync(UserId)
            });
        }

        SetResult(result, "Added to your cart. Keep shopping, or open your cart when you are ready to check out.");

        // Stay on the page the shopper was browsing. The cart is opened from the navbar when they are finished.
        if (Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl!);

        return RedirectToAction("Index", "Shopping");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity(Guid productId, int quantity)
    {
        SetResult(await _orders.UpdateQuantityAsync(UserId, productId, quantity), "Quantity updated.");
        return RedirectToAction(nameof(Cart));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveItem(Guid productId)
    {
        SetResult(await _orders.RemoveItemAsync(UserId, productId), "Item removed from your cart.");
        return RedirectToAction(nameof(Cart));
    }

    public async Task<IActionResult> Checkout()
    {
        ViewData["Title"] = "Checkout | LeafLine";

        var cart = await _orders.BuildCartAsync(UserId);
        if (cart.Lines.Count == 0)
        {
            TempData["Error"] = "Your cart is empty.";
            return RedirectToAction(nameof(Cart));
        }

        if (!cart.CanCheckout)
        {
            TempData["Error"] = "Some items in your cart need attention before you can check out.";
            return RedirectToAction(nameof(Cart));
        }

        var user = await _userManager.FindByIdAsync(UserId);
        var model = new CheckoutViewModel
        {
            RecipientName = $"{user?.FirstName} {user?.LastName}".Trim(),
            Cart = cart,
            SupportedCities = await _orders.GetSupportedCitiesAsync()
        };

        return View(ViewFolder + "Checkout.cshtml", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel form)
    {
        ViewData["Title"] = "Checkout | LeafLine";

        var cart = await _orders.BuildCartAsync(UserId);
        var supportedCities = await _orders.GetSupportedCitiesAsync();

        foreach (var error in OrderService.ValidateCheckout(cart, form.City, supportedCities))
            ModelState.AddModelError(string.Empty, error);

        // Check payment settings before creating an order, so a missing setting does not leave a pending order behind.
        if (!_payments.IsConfigured)
            ModelState.AddModelError(string.Empty,
                "Online payment is not available right now, so your order was not placed. Your cart is still saved. Please try again later.");

        if (!ModelState.IsValid)
        {
            form.Cart = cart;
            form.SupportedCities = supportedCities;
            return View(ViewFolder + "Checkout.cshtml", form);
        }

        var order = await _orders.CreatePendingOrderAsync(UserId, form, cart);

        var returnUrl = Url.Action(nameof(PaymentReturn), "Purchase", new { orderId = order.Id }, Request.Scheme)!;

        PaymentStart start;
        try
        {
            start = await _payments.StartAsync(order, returnUrl);
        }
        catch (PaymentProviderException ex)
        {
            // Close the pending order so it is not left waiting for a payment that never started. The cart is kept.
            await _orders.CompletePaymentAsync(order.Id, UserId, PaymentOutcome.Failed);

            ModelState.AddModelError(string.Empty, $"{ex.Message} Your cart is still saved.");
            form.Cart = cart;
            form.SupportedCities = supportedCities;
            return View(ViewFolder + "Checkout.cshtml", form);
        }

        await _orders.AttachPaymentReferenceAsync(order.Id, start.ProviderReference);

        return Redirect(start.RedirectUrl);
    }

    /// <summary>The shopper returns here from the payment page, whether the payment succeeded or failed.</summary>
    public async Task<IActionResult> PaymentReturn(Guid orderId)
    {
        var order = await _orders.GetOwnedOrderAsync(UserId, orderId);
        if (order is null)
            return NotFound();

        var outcome = await _payments.CompleteAsync(order, Request.Query);
        var result = await _orders.CompletePaymentAsync(orderId, UserId, outcome);

        if (result.Succeeded)
        {
            TempData["Success"] = "Payment confirmed. Thank you for your order.";
            return RedirectToAction("OrderInfo", "Order", new { id = orderId });
        }

        TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Checkout));
    }

    /// <summary>Stand-in for the PayPal Sandbox approval page in the demo.</summary>
    public async Task<IActionResult> SimulatedPayment(Guid orderId)
    {
        var order = await _orders.GetOwnedOrderAsync(UserId, orderId);
        if (order is null)
            return NotFound();

        if (order.PaymentStatus != PaymentStatus.Pending)
            return RedirectToAction("OrderInfo", "Order", new { id = orderId });

        ViewData["Title"] = "Sandbox payment | LeafLine";
        return View(ViewFolder + "SimulatedPayment.cshtml", order);
    }

    private bool IsJsonRequest() =>
        Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);

    private void SetResult(ServiceResult result, string successMessage)
    {
        if (result.Succeeded)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = result.Error;
    }
}
