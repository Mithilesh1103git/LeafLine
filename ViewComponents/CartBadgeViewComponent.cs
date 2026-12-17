using System.Security.Claims;
using LeafLine.Models.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeafLine.ViewComponents;

/// <summary>Shows how many items are in the signed-in shopper's cart, for the navbar. Renders nothing when the cart is empty or no one is signed in.</summary>
public sealed class CartBadgeViewComponent : ViewComponent
{
    private readonly ApplicationDbContext _db;

    public CartBadgeViewComponent(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
            return View(0);

        var count = await _db.CartItems.AsNoTracking()
            .Where(i => i.Cart.UserId == userId)
            .SumAsync(i => (int?)i.Quantity) ?? 0;

        return View(count);
    }
}
