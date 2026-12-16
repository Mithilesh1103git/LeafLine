using LeafLine.Models.Database;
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

// Roles are always seeded so that sign-up can assign the Shopper role, and delivery cities are always present.
await DbSeeder.SeedRolesAsync(app.Services);
await DbSeeder.SeedDeliveryCitiesAsync(app.Services);

// Demo customer is only seeded when a password is supplied via configuration
// (e.g. `dotnet user-secrets set "Seed:DemoCustomerPassword" "..."`). No default password is shipped.
var demoCustomerPassword = app.Configuration["Seed:DemoCustomerPassword"];
if (!string.IsNullOrWhiteSpace(demoCustomerPassword))
{
    await DbSeeder.SeedUserAsync(app.Services, demoCustomerPassword);
}

// The store administrator is created only when both values are configured
// (e.g. `dotnet user-secrets set "Seed:AdminEmail" "..."` and `"Seed:AdminPassword" "..."`).
var adminEmail = app.Configuration["Seed:AdminEmail"];
var adminPassword = app.Configuration["Seed:AdminPassword"];
if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
{
    await DbSeeder.SeedAdminAsync(app.Services, adminEmail, adminPassword);
}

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

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
