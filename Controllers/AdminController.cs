using System.Security.Claims;
using LeafLine.Models;
using LeafLine.Models.Database;
using LeafLine.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeafLine.Controllers;

// Every action in this controller requires the Admin role, checked on the server.
[Authorize(Roles = AppRoles.Admin)]
public class AdminController : Controller
{
    private const int LowStockThreshold = 5;

    private readonly ApplicationDbContext _db;
    private readonly OrderService _orders;

    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(ApplicationDbContext db, OrderService orders, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _orders = orders;
        _userManager = userManager;
    }

    // ---------- Password reset for a user ----------

    public IActionResult ResetUserPassword()
    {
        ViewData["Title"] = "Reset a user's password | LeafLine Admin";
        return View();
    }

    // Creates a one-time reset link. The admin gives it to the user. Nothing is emailed, and the link is shown only here.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetUserPassword(string email)
    {
        ViewData["Title"] = "Reset a user's password | LeafLine Admin";

        var user = string.IsNullOrWhiteSpace(email) ? null : await _userManager.FindByEmailAsync(email.Trim());
        if (user is null)
        {
            ViewData["Error"] = "No account has that email address.";
            return View();
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        ViewData["ResetLink"] = Url.Action("ResetPassword", "Auth", new { userId = user.Id, token }, Request.Scheme);
        ViewData["ResetEmail"] = user.Email;
        return View();
    }

    private string AdminUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Admin | LeafLine";

        var model = new AdminDashboardViewModel
        {
            TotalProducts = await _db.Products.CountAsync(),
            ActiveProducts = await _db.Products.CountAsync(p => p.IsActive),
            PlantCount = await _db.Products.CountAsync(p => p.Type == ProductType.Plant),
            LowStockCount = await _db.Products.CountAsync(p => p.IsActive && p.StockQuantity <= LowStockThreshold),
            NeedsReviewCount = await _db.Orders.CountAsync(o => o.Status == OrderStatus.NeedsReview)
        };

        return View(model);
    }

    // ---------- Products ----------

    // Lists every product, including inactive ones, so administrators can reactivate them.
    public async Task<IActionResult> Products([FromQuery] AdminProductFilter filter)
    {
        ViewData["Title"] = "Products | LeafLine Admin";

        if (!ModelState.IsValid)
            return View(new AdminProductListViewModel { Filter = filter });

        var query = _db.Products.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = $"%{EscapeLike(filter.Search.Trim())}%";
            query = query.Where(p => EF.Functions.ILike(p.Name, pattern));
        }

        if (filter.Type is { } type)
            query = query.Where(p => p.Type == type);

        var products = await query.OrderBy(p => p.Name).ToListAsync();

        return View(new AdminProductListViewModel { Filter = filter, Products = products });
    }

    public IActionResult CreateProduct()
    {
        ViewData["Title"] = "New product | LeafLine Admin";
        ViewData["Mode"] = "Create";
        return View("ProductForm", new ProductFormModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProduct(ProductFormModel model)
    {
        if (!ModelState.IsValid)
            return ShowProductForm("Create", model);

        var product = new Product();
        ApplyForm(model, product);

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"“{product.Name}” was added to the catalogue.";
        return RedirectToAction(nameof(Products));
    }

    public async Task<IActionResult> EditProduct(Guid id)
    {
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return NotFound();

        return ShowProductForm("Edit", ToForm(product));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProduct(Guid id, ProductFormModel model)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return NotFound();

        if (!ModelState.IsValid)
            return ShowProductForm("Edit", model);

        ApplyForm(model, product);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"“{product.Name}” was updated.";
        return RedirectToAction(nameof(Products));
    }

    // Deactivates or reactivates a product. Products are never deleted, so order history stays intact.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleProductActive(Guid id)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return NotFound();

        product.IsActive = !product.IsActive;
        await _db.SaveChangesAsync();

        TempData["Success"] = product.IsActive
            ? $"“{product.Name}” is active again."
            : $"“{product.Name}” was deactivated and is hidden from shoppers.";
        return RedirectToAction(nameof(Products));
    }

    // ---------- Orders ----------

    public async Task<IActionResult> Orders([FromQuery] AdminOrderFilter filter)
    {
        ViewData["Title"] = "Orders | LeafLine Admin";

        if (!ModelState.IsValid)
            return View(new AdminOrderListViewModel { Filter = filter });

        var query = _db.Orders.AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Items)
            .Include(o => o.Delivery)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = $"%{EscapeLike(filter.Search.Trim())}%";
            query = query.Where(o => EF.Functions.ILike(o.OrderNumber, pattern) || EF.Functions.ILike(o.RecipientName, pattern));
        }

        if (filter.Status is { } status)
            query = query.Where(o => o.Status == status);

        var orders = await query.OrderByDescending(o => o.CreatedAtUtc).ToListAsync();

        return View(new AdminOrderListViewModel { Filter = filter, Orders = orders });
    }

    public async Task<IActionResult> OrderDetail(Guid id)
    {
        ViewData["Title"] = "Order detail | LeafLine Admin";

        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Items)
            .Include(o => o.Delivery)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null)
            return NotFound();

        var history = await _db.OrderStatusChanges.AsNoTracking()
            .Where(c => c.OrderId == id)
            .OrderBy(c => c.ChangedAtUtc)
            .ToListAsync();

        var deliveryOptions = order.Delivery is null
            ? new List<DeliveryStatus>()
            : Enum.GetValues<DeliveryStatus>()
                .Where(s => s == order.Delivery.Status || DeliveryStatusRules.CanChange(order.Delivery.Status, s))
                .ToList();

        return View(new AdminOrderDetailViewModel
        {
            Order = order,
            NextOrderStatuses = OrderStatusRules.NextStatuses(order.Status),
            DeliveryStatusOptions = deliveryOptions,
            History = history
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeOrderStatus(Guid id, OrderStatus status, string? note)
    {
        var result = await _orders.ChangeOrderStatusAsync(id, status, AdminUserId, note);
        SetResult(result, $"Order status changed to {status}.");
        return RedirectToAction(nameof(OrderDetail), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDelivery(Guid id, DeliveryStatus status, string? carrier, string? trackingNumber, string? note)
    {
        var result = await _orders.UpdateDeliveryAsync(id, status, carrier, trackingNumber, AdminUserId, note);
        SetResult(result, "Delivery updated.");
        return RedirectToAction(nameof(OrderDetail), new { id });
    }

    // ---------- Contact Us details ----------

    public async Task<IActionResult> Contact()
    {
        ViewData["Title"] = "Contact details | LeafLine Admin";

        var current = await _db.StoreContacts.AsNoTracking().FirstOrDefaultAsync(c => c.Id == StoreContact.SingletonId);
        return View(new AdminContactViewModel
        {
            SupportEmail = current?.SupportEmail ?? string.Empty,
            SupportPhone = current?.SupportPhone ?? string.Empty
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Contact(AdminContactViewModel model)
    {
        ViewData["Title"] = "Contact details | LeafLine Admin";

        if (!ModelState.IsValid)
            return View(model);

        var contact = await _db.StoreContacts.FirstOrDefaultAsync(c => c.Id == StoreContact.SingletonId);
        if (contact is null)
        {
            contact = new StoreContact { Id = StoreContact.SingletonId };
            _db.StoreContacts.Add(contact);
        }

        contact.SupportEmail = model.SupportEmail.Trim();
        contact.SupportPhone = model.SupportPhone.Trim();
        contact.UpdatedAtUtc = DateTimeOffset.UtcNow;
        contact.UpdatedByUserId = AdminUserId;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Contact details updated. The Contact Us page now shows the new details.";
        return RedirectToAction(nameof(Contact));
    }

    // ---------- Delivery cities ----------

    public async Task<IActionResult> Cities()
    {
        ViewData["Title"] = "Delivery cities | LeafLine Admin";

        var cities = await _db.DeliveryCities.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        return View(new AdminCitiesViewModel { Cities = cities });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCity(string name)
    {
        var trimmed = (name ?? string.Empty).Trim();

        if (trimmed.Length == 0 || trimmed.Length > 100)
        {
            TempData["Error"] = "Enter a city name of up to 100 characters.";
            return RedirectToAction(nameof(Cities));
        }

        var lower = trimmed.ToLowerInvariant();
        if (await _db.DeliveryCities.AnyAsync(c => c.Name.ToLower() == lower))
        {
            TempData["Error"] = $"{trimmed} is already in the list.";
            return RedirectToAction(nameof(Cities));
        }

        _db.DeliveryCities.Add(new DeliveryCity { Name = trimmed });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{trimmed} was added. Plants can now be delivered there.";
        return RedirectToAction(nameof(Cities));
    }

    // Deactivating a city blocks new plant orders there. Existing orders keep their address.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCity(Guid id)
    {
        var city = await _db.DeliveryCities.FirstOrDefaultAsync(c => c.Id == id);
        if (city is null)
            return NotFound();

        city.IsActive = !city.IsActive;
        await _db.SaveChangesAsync();

        TempData["Success"] = city.IsActive
            ? $"{city.Name} is open for plant deliveries."
            : $"{city.Name} is closed for new plant orders.";
        return RedirectToAction(nameof(Cities));
    }

    // ---------- Helpers ----------

    private IActionResult ShowProductForm(string mode, ProductFormModel model)
    {
        ViewData["Mode"] = mode;
        ViewData["Title"] = mode == "Create" ? "New product | LeafLine Admin" : "Edit product | LeafLine Admin";
        return View("ProductForm", model);
    }

    private void SetResult(ServiceResult result, string successMessage)
    {
        if (result.Succeeded)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = result.Error;
    }

    // Plant-only fields are cleared for pots and supplies so stale values are not kept.
    private static void ApplyForm(ProductFormModel model, Product product)
    {
        var isPlant = model.Type == ProductType.Plant;

        product.Name = model.Name.Trim();
        product.Type = model.Type;
        product.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        product.Price = model.Price;
        product.CurrencyCode = model.CurrencyCode.Trim().ToUpperInvariant();
        product.ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl) ? null : model.ImageUrl.Trim();
        product.StockQuantity = model.StockQuantity;
        product.IsActive = model.IsActive;

        product.LightRequirement = isPlant ? model.Light : null;
        product.WateringGuidance = isPlant ? model.WateringGuidance?.Trim() : null;
        product.IsPetSafe = isPlant ? model.IsPetSafe : null;
        product.GrowingEnvironment = isPlant ? model.GrowingSpace : null;
        product.PlantSize = isPlant ? model.PlantSize?.Trim() : null;
    }

    private static ProductFormModel ToForm(Product product) => new()
    {
        Id = product.Id,
        Name = product.Name,
        Type = product.Type,
        Description = product.Description,
        Price = product.Price,
        CurrencyCode = product.CurrencyCode,
        ImageUrl = product.ImageUrl,
        StockQuantity = product.StockQuantity,
        Light = product.LightRequirement,
        WateringGuidance = product.WateringGuidance,
        IsPetSafe = product.IsPetSafe,
        GrowingSpace = product.GrowingEnvironment,
        PlantSize = product.PlantSize,
        IsActive = product.IsActive
    };

    // Escapes LIKE wildcards so searches match literally. Npgsql's ILIKE uses backslash as the escape character.
    private static string EscapeLike(string input) =>
        input.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
