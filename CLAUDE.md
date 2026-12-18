# CLAUDE.md

Guidance for Claude Code when working in this repository.

## What this project is

LeafLine is an ASP.NET Core MVC web store for plants, pots, and gardening supplies. It is a solo course project.

- **Source of truth for requirements:** `Design/PRD.md`. Read it before adding features. Business rules in its section 8 are binding.
- **Progress and next steps:** `PLAN.md`. Update it when you finish or change a feature.
- **Session logs:** `logs/`. The course submission needs prompt and session logs with secrets removed.

## Stack

- .NET 11 (`net11.0`), ASP.NET Core MVC with Razor views
- ASP.NET Core Identity (`ApplicationUser : IdentityUser`, `IdentityRole`), cookie authentication
- EF Core 11 with Npgsql (PostgreSQL), `ApplicationDbContext : IdentityDbContext<ApplicationUser>`
- Bootstrap 5 (dark theme via `data-bs-theme`), jQuery, custom CSS in `wwwroot/css`

## Build and run

```
dotnet build
dotnet run
```

Open `LeafLine.sln` in Visual Studio. It contains both the web app and the test project.

Tests live in `tests/LeafLine.Tests` (xUnit). They cover the order and delivery status rules, delivery-city eligibility, checkout validation, and the simulated payment outcomes. They don't need a database. Run them with:

```
dotnet test tests/LeafLine.Tests -p:UseAppHost=false -p:BaseOutputPath="$TEMP/leafline-tests-bin/"
```

The stock and access tests need a PostgreSQL database whose name contains "test", set in LEAFLINE_TEST_CONNECTION. Without it they are skipped. The `BaseOutputPath` setting keeps the build away from the app's locked `bin` folder when the app is running. `LeafLine.csproj` excludes `tests\**` from compilation, so test code never ends up in the web app.

- The database connection string is `ConnectionStrings:DefaultConnection`. It is not in the repo. Supply it with user secrets or an environment variable.
- If a running `LeafLine` process holds `bin\Debug\net11.0\LeafLine.exe`, `dotnet build` fails with MSB3027/MSB3021. Do not kill the user's process. To check compilation, build to a temporary folder:
  ```
  dotnet build -o "$TEMP/leafline-verify" -p:UseAppHost=false
  ```
- Migrations live in `Migrations/`. Add new ones with `dotnet ef migrations add <Name>`. Migrations are not applied automatically, so run `dotnet ef database update` yourself, and only after the user confirms the target database.

## Configuration keys

Set these with `dotnet user-secrets set "<key>" "<value>"`. Never commit values.

| Key | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | PostgreSQL connection |
| `Seed:DemoCustomerPassword` | Creates `demo@leafline.com` (role Shopper) at startup. Skipped when unset. |
| `Seed:AdminEmail` + `Seed:AdminPassword` | Creates the store admin and grants the Admin role at startup. Both must be set. |

## Authorization rules

- Roles are `AppRoles.Admin` and `AppRoles.Shopper` (`Models/AuthManagement/AppRoles.cs`). Roles are seeded at startup.
- Public sign-up always assigns `Shopper`. Nothing public may grant `Admin`.
- Enforce access on the server with `[Authorize]` attributes or explicit checks. Hiding a link is not authorization.
- `AdminController` is `[Authorize(Roles = AppRoles.Admin)]`.
- Unauthenticated users are sent to `/Auth/UserLogin`. Signed-in users without permission are sent to `/Home/Index`. Both are set in `Program.cs`.
- Keep `app.UseAuthentication()` before `app.UseAuthorization()` in `Program.cs`.

## Code layout

- Controllers: HomeController, AuthController (sign-in and sign-up), ShoppingController (catalogue), AdminController (admin workflows), PurchaseController (cart, checkout, and payment return), and OrderController (order history and delivery tracking).
- Services: OrderService contains cart, checkout, order, stock, payment-state, and delivery-status rules. Services/Payments/PaymentProvider.cs defines the payment boundary. PayPalPaymentProvider is registered in Program.cs; SimulatedPaymentProvider is kept for demos and tests only.
- Models/Database: EF entities include Product, Order, OrderItem, Delivery, ApplicationUser, Cart, CartItem, DeliveryCity, and OrderStatusChange, with ApplicationDbContext. DbSeeder is in CreateApplicationUser.cs.
- Models/AuthManagement, Models/Shopping, Models/Admin, Models/OrderManagement, and Models/PurchaseManagement contain area-specific view models.
- Views/Shared/_Layout.cshtml is the main layout. Views/Auth and Views/Home/Index.cshtml are standalone pages with their own HTML and palette. Purchase and order views live in Views/PurchaseManagement and Views/OrderManagement.
- Data/MockData.cs contains landing-page content; it is not product catalogue data.

## Conventions

- Money is `decimal`. Product prices and order totals are stored in INR by default.
- Order items and order addresses are snapshots, so later catalogue edits do not change past orders.
- Products are deactivated, never deleted. Orders and payments are never hard-deleted.
- Plant products need light, watering guidance, pet safety, indoor/outdoor, and size. Pots and supplies must not keep plant-only fields.
- Search with `EF.Functions.ILike` and escape `%`, `_`, and `\` in user input (see `ShoppingController.EscapeLike`).
- Validate query-string filters on the server. Use `[FromQuery]` filter models.
- Use `[ValidateAntiForgeryToken]` on every state-changing POST.
- Views use the app palette: dark background, sage accent, Playfair headings, DM Sans body. Theme variables are in `wwwroot/css/app-theme.css`.

## Known gaps and issues

- PayPal Sandbox credentials were verified with a token request. A real approval on the sandbox page has not been done by hand. SimulatedPaymentProvider trusts the return query and must not be used for real payments.
- Catalogue seeding runs at startup (Data/CatalogueSeeder.cs): 25 plants, 5 pots, and 5 supplies, plus six delivery cities. Products are only added when missing.
- Cart, checkout, order creation, order history, delivery tracking, and admin order/delivery/city actions now exist in the working tree, but they still need end-to-end verification against the intended database.
- Cart writes (add, update quantity, remove) retry after a write conflict, log it, and re-read the cart (OrderService.RunCartWriteAsync). Real concurrent use has not been tested.
- AuthController.Login writes the user's email to the console. Remove or mask it before production.
- The "Forgot password?" link on the sign-in page points to a non-existent Account controller.
- Email confirmation is not implemented. New accounts are created with EmailConfirmed unset.
- obj/ and bin/ are currently tracked in git even though .gitignore lists them. Untrack them with git rm -r --cached obj bin. Confirm with the user before running it.

## Working rules for this repo

- Do not commit or push unless the user asks.
- Do not put secrets, real passwords, or connection strings in code, config files, or logs.
- When you change behaviour the PRD covers, update PLAN.md.
- Check the working tree before editing. The user may change files while you work.
- Migrations are not applied automatically. Apply them only after the user confirms the target database.
- For DbUpdateConcurrencyException, inspect the affected entity and failed SQL operation. Do not suppress the exception or retry blindly; preserve cart quantities and stock rules.
- Before changing checkout or payment behavior, read the corresponding PRD business rules. Mark an order paid only after the payment provider's result is verified.
