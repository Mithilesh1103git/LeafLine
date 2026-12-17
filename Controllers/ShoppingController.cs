using System.Security.Claims;
using LeafLine.Models;
using LeafLine.Models.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeafLine.Controllers;

public class ShoppingController : Controller
{
    private readonly ApplicationDbContext _db;

    public ShoppingController(ApplicationDbContext db)
    {
        _db = db;
    }

    // Public catalogue: browsing does not require sign-in.
    public async Task<IActionResult> Index([FromQuery] ShoppingFilter filter)
    {
        ViewData["Title"] = "Shop | LeafLine";

        if (filter.MinPrice is decimal min && filter.MaxPrice is decimal max && min > max)
            ModelState.AddModelError(nameof(ShoppingFilter.MaxPrice), "Maximum price must be at least the minimum price.");

        if (!ModelState.IsValid)
            return View("Shopping", new ShoppingViewModel { Filter = filter });

        // Only active products are listed; inactive products are not purchasable.
        var query = _db.Products.AsNoTracking().Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = $"%{EscapeLike(filter.Search.Trim())}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.Name, pattern) ||
                (p.Description != null && EF.Functions.ILike(p.Description, pattern)));
        }

        if (filter.Type is { } type)
            query = query.Where(p => p.Type == type);

        // Plant-only filters naturally exclude pots and supplies, which leave these fields null.
        if (filter.Light is { } light)
            query = query.Where(p => p.LightRequirement == light);

        if (filter.PetSafe is { } petSafe)
            query = query.Where(p => p.IsPetSafe == petSafe);

        if (filter.GrowingSpace is { } space)
            query = query.Where(p => p.GrowingEnvironment == space);

        if (filter.MinPrice is { } minPrice)
            query = query.Where(p => p.Price >= minPrice);

        if (filter.MaxPrice is { } maxPrice)
            query = query.Where(p => p.Price <= maxPrice);

        query = filter.Sort switch
        {
            "price-asc" => query.OrderBy(p => p.Price).ThenBy(p => p.Name),
            "price-desc" => query.OrderByDescending(p => p.Price).ThenBy(p => p.Name),
            _ => query.OrderBy(p => p.Name)
        };

        var products = await query
            .Select(p => new ProductCard(
                p.Id,
                p.Name,
                p.Type,
                p.Description,
                p.Price,
                p.CurrencyCode,
                p.ImageUrl,
                p.StockQuantity,
                p.LightRequirement,
                p.IsPetSafe,
                p.GrowingEnvironment,
                p.PlantSize,
                p.WateringGuidance))
            .ToListAsync();

        return View("Shopping", new ShoppingViewModel
        {
            Filter = filter,
            Products = products,
            CartQuantities = await CartQuantitiesAsync()
        });
    }

    // Product page. Inactive products are not shown, so they return 404 like unknown ids.
    public async Task<IActionResult> Details(Guid id)
    {
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
        if (product is null)
            return NotFound();

        var cities = await _db.DeliveryCities.AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => c.Name)
            .ToListAsync();

        ViewData["Title"] = $"{product.Name} | LeafLine";
        var quantities = await CartQuantitiesAsync();

        return View(new ProductDetailViewModel
        {
            Product = product,
            SupportedCities = cities,
            QuantityInCart = quantities.GetValueOrDefault(product.Id)
        });
    }

    // Quantities already in the signed-in shopper's cart, so product cards can show them. Anonymous visitors have no cart.
    private async Task<Dictionary<Guid, int>> CartQuantitiesAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (User.Identity?.IsAuthenticated != true || userId is null)
            return new Dictionary<Guid, int>();

        return await _db.CartItems.AsNoTracking()
            .Where(i => i.Cart.UserId == userId)
            .ToDictionaryAsync(i => i.ProductId, i => i.Quantity);
    }

    // Escapes LIKE wildcards so a search for "50%" matches literally. Npgsql's ILIKE uses backslash as the escape character.
    private static string EscapeLike(string input) =>
        input.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
