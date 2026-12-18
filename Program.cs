using System.Security.Claims;
using LeafLine.Models.Database;
using Microsoft.AspNetCore.Authentication;
using LeafLine.Services;
using LeafLine.Services.Payments;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")
        )
);

builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();

// Send unauthenticated visitors to the sign-in page, and signed-in users without permission to the home page.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Auth/UserLogin";
    options.AccessDeniedPath = "/Home/Index";
});

// Cart, checkout, and order rules.
builder.Services.AddScoped<OrderService>();

// Payments use PayPal Sandbox. Credentials come from user secrets (PayPal:ClientId, PayPal:ClientSecret).
builder.Services.Configure<PayPalOptions>(builder.Configuration.GetSection(PayPalOptions.SectionName));
builder.Services.AddHttpClient<IPaymentProvider, PayPalPaymentProvider>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
}

// Roles are always seeded so that sign-up can assign the Shopper role, and delivery cities are always present.
await DbSeeder.SeedRolesAsync(app.Services);
await DbSeeder.SeedDeliveryCitiesAsync(app.Services);
await DbSeeder.SeedStoreContactAsync(app.Services);

// Demo customer is only seeded when a password is supplied via configuration
// (e.g. `dotnet user-secrets set "Seed:DemoCustomerPassword" "..."`). No default password is shipped.
var demoCustomerPassword = app.Configuration["Seed:DemoCustomerPassword"];
if (!string.IsNullOrWhiteSpace(demoCustomerPassword))
{
    // Seed:ResetDemoCustomerPassword=true applies Seed:DemoCustomerPassword to an existing demo account. Use it once, then remove it.
    var resetDemoPassword = string.Equals(app.Configuration["Seed:ResetDemoCustomerPassword"], "true", StringComparison.OrdinalIgnoreCase);
    await DbSeeder.SeedUserAsync(app.Services, demoCustomerPassword, resetDemoPassword);
}

// The store administrator is created only when both values are configured
// (e.g. `dotnet user-secrets set "Seed:AdminEmail" "..."` and `"Seed:AdminPassword" "..."`).
var adminEmail = app.Configuration["Seed:AdminEmail"];
var adminPassword = app.Configuration["Seed:AdminPassword"];
if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
{
    // Seed:ResetAdminPassword=true applies Seed:AdminPassword to an existing admin account. Use it once, then remove it.
    var resetAdminPassword = string.Equals(app.Configuration["Seed:ResetAdminPassword"], "true", StringComparison.OrdinalIgnoreCase);
    await DbSeeder.SeedAdminAsync(app.Services, adminEmail, adminPassword, resetAdminPassword);
}

// Sample catalogue (25 plants, 10 pots and supplies). Runs after migrations and adds only products that are missing.
await LeafLine.Data.CatalogueSeeder.SeedProductsAsync(app.Services);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();

}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();

// A login cookie can outlive its user, for example after the database is rebuilt. Identity only re-checks
// the security stamp every 30 minutes, so a stale cookie could still reach cart code and break the
// Carts -> AspNetUsers foreign key. Check every signed-in request against the same database, and sign out
// any cookie whose user no longer exists.
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userManager = context.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var user = userId is null ? null : await userManager.FindByIdAsync(userId);

        if (user is null)
        {
            await context.SignOutAsync();
            context.User = new ClaimsPrincipal(new ClaimsIdentity());

            // Static files and the sign-in pages themselves continue as an anonymous request.
            var isStaticFile = Path.HasExtension(context.Request.Path.Value);
            var isAuthPage = context.Request.Path.StartsWithSegments("/Auth", StringComparison.OrdinalIgnoreCase);

            if (!isStaticFile && !isAuthPage)
            {
                // AJAX callers (cart.js) get 401 and send the shopper to sign-in themselves.
                if (context.Request.Headers.ContainsKey("X-Requested-With"))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return;
                }

                var returnUrl = Uri.EscapeDataString(context.Request.Path + context.Request.QueryString);
                context.Response.Redirect($"/Auth/UserLogin?returnUrl={returnUrl}");
                return;
            }
        }
    }

    await next();
});

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();

// Lets the integration tests host this app (see tests/LeafLine.Tests).
public partial class Program { }
