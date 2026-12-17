using LeafLine.Models;
using LeafLine.Models.Database;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LeafLine.ViewComponents;

public sealed record ProfileMenuModel(string DisplayName, string Initials, bool IsAdmin);

/// <summary>The profile circle in the navbar and its dropdown. Renders nothing when no user is signed in.</summary>
public sealed class ProfileMenuViewComponent : ViewComponent
{
    private readonly UserManager<ApplicationUser> _userManager;

    public ProfileMenuViewComponent(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var user = await _userManager.GetUserAsync(UserClaimsPrincipal);
        if (user is null)
            return Content(string.Empty);

        var first = user.FirstName?.Trim() ?? string.Empty;
        var last = user.LastName?.Trim() ?? string.Empty;

        var name = $"{first} {last}".Trim();
        if (name.Length == 0)
            name = user.Email ?? "Account";

        var initials = (first.Length > 0 ? first[0].ToString() : string.Empty) +
                       (last.Length > 0 ? last[0].ToString() : string.Empty);
        if (initials.Length == 0)
            initials = (user.Email ?? "?")[..1].ToUpperInvariant();

        var isAdmin = UserClaimsPrincipal.IsInRole(AppRoles.Admin);

        return View(new ProfileMenuModel(name, initials.ToUpperInvariant(), isAdmin));
    }
}
