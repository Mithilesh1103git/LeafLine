using System.Security.Claims;
using LeafLine.Models;
using LeafLine.Models.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeafLine.Controllers;

/// <summary>Order details and delivery tracking for the signed-in shopper. Shoppers only see their own orders.</summary>
[Authorize]
public class OrderController : Controller
{
    private const string ViewFolder = "~/Views/OrderManagement/";

    private readonly ApplicationDbContext _db;

    public OrderController(ApplicationDbContext db)
    {
        _db = db;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public IActionResult Index() => RedirectToAction(nameof(ListOrders));

    /// <summary>Optional order history. Not part of the purchase journey. Pending payments are not listed.</summary>
    public async Task<IActionResult> ListOrders()
    {
        ViewData["Title"] = "My orders | LeafLine";

        var orders = await _db.Orders.AsNoTracking()
            .Where(o => o.UserId == UserId && o.PaymentStatus != PaymentStatus.Pending)
            .Include(o => o.Items)
            .Include(o => o.Delivery)
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync();

        return View(ViewFolder + "ListOrders.cshtml", orders);
    }

    public async Task<IActionResult> OrderInfo(Guid id)
    {
        var order = await OwnedOrderAsync(id);
        if (order is null)
            return NotFound();

        ViewData["Title"] = $"Order {order.OrderNumber} | LeafLine";
        return View(ViewFolder + "OrderInfo.cshtml", order);
    }

    public async Task<IActionResult> DeliveryInfo(Guid id)
    {
        var order = await OwnedOrderAsync(id);
        if (order is null)
            return NotFound();

        var history = await _db.OrderStatusChanges.AsNoTracking()
            .Where(c => c.OrderId == id && c.Field == "Delivery")
            .OrderBy(c => c.ChangedAtUtc)
            .ToListAsync();

        ViewData["Title"] = $"Delivery for {order.OrderNumber} | LeafLine";
        return View(ViewFolder + "DeliveryInfo.cshtml", new DeliveryInfoViewModel { Order = order, History = history });
    }

    private Task<Order?> OwnedOrderAsync(Guid id) =>
        _db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.Delivery)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);
}
