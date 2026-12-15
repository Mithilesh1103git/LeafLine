using LeafLine.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LeafLine.Models.Database;

public class CreateApplicationUser
{
}

public class DbSeeder
{
    /// <summary>Creates the Admin and Shopper roles if they do not exist.</summary>
    public static async Task SeedRolesAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var roleName in new[] { AppRoles.Admin, AppRoles.Shopper })
        {
            if (await roleManager.RoleExistsAsync(roleName))
                continue;

            var result = await roleManager.CreateAsync(new IdentityRole(roleName));

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ", result.Errors.Select(error => error.Description)));
            }
        }
    }

    public static async Task SeedUserAsync(IServiceProvider services, string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("A demo customer password must be supplied.", nameof(password));

        using var scope = services.CreateScope();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        const string email = "demo@leafline.com";

        var existingUser = await userManager.FindByEmailAsync(email);

        if (existingUser is null)
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailID = email, // required by your current database schema
                EmailConfirmed = true,
                FirstName = "Demo",
                LastName = "Customer",
                Name = "Demo Customer",
                DisplayName = "Demo Customer"
            };

            var result = await userManager.CreateAsync(user, password);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ", result.Errors.Select(error => error.Description)));
            }

            await AddToRoleOrThrowAsync(userManager, user, AppRoles.Shopper);
        }
    }

    /// <summary>
    /// Creates the store administrator from configuration and grants the Admin role.
    /// The password is only used when the account is first created.
    /// </summary>
    public static async Task SeedAdminAsync(IServiceProvider services, string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("An admin email and password must be supplied.");

        using var scope = services.CreateScope();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var admin = await userManager.FindByEmailAsync(email);

        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailID = email,
                EmailConfirmed = true,
                FirstName = "Store",
                LastName = "Administrator",
                Name = "Store Administrator",
                DisplayName = "Administrator"
            };

            var result = await userManager.CreateAsync(admin, password);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ", result.Errors.Select(error => error.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(admin, AppRoles.Admin))
            await AddToRoleOrThrowAsync(userManager, admin, AppRoles.Admin);
    }

    /// <summary>Adds the PRD's starting delivery cities. Existing cities are left unchanged.</summary>
    public static async Task SeedDeliveryCitiesAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        string[] cities = ["Bengaluru", "Chennai", "Delhi", "Hyderabad", "Mumbai", "Pune"];

        var existing = await db.DeliveryCities.Select(c => c.Name).ToListAsync();
        var missing = cities.Where(name => !existing.Contains(name, StringComparer.OrdinalIgnoreCase)).ToList();

        if (missing.Count == 0)
            return;

        db.DeliveryCities.AddRange(missing.Select(name => new DeliveryCity { Name = name }));
        await db.SaveChangesAsync();
    }

    private static async Task AddToRoleOrThrowAsync(UserManager<ApplicationUser> userManager, ApplicationUser user, string role)
    {
        var result = await userManager.AddToRoleAsync(user, role);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", result.Errors.Select(error => error.Description)));
        }
    }
}
