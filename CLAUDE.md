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

- `Controllers/`: `HomeController`, `AuthController` (sign-in and sign-up), `ShoppingController` (public catalogue), `AdminController` (admin area). `OrderController` and `PurchaseController` are still placeholders.
- `Models/Database/`: EF entities (`Product`, `Order`, `OrderItem`, `Delivery`, `ApplicationUser`) and `ApplicationDbContext`. `DbSeeder` is in `CreateApplicationUser.cs`.
- `Models/AuthManagement/`, `Models/Shopping/`, `Models/Admin/`: view models for their areas.
- `Models/OrderManagement/`, `Models/PurchaseManagement/`, `Views/OrderManagement/`: placeholders, not implemented.
- `Views/Shared/_Layout.cshtml`: the main layout. `Views/Auth/`, `Views/Home/Index.cshtml`: standalone pages with their own HTML and palette.
- `Data/MockData.cs`: landing-page content. It is not product data.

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

- Checkout, cart, PayPal Sandbox, order creation, delivery status, and delivery-city management are not built.
- Stock is not decremented anywhere yet.
- No catalogue seed data. The PRD requires at least 25 plants and 10 pots or supplies, and at least six delivery cities.
- `AuthController.Login` writes the user's email to the console. Remove or mask it before production.
- The "Forgot password?" link on the sign-in page points to a non-existent `Account` controller.
- Email confirmation is not implemented. New accounts are created with `EmailConfirmed` unset.
- `obj/` and `bin/` are currently tracked in git even though `.gitignore` lists them. Untrack them with `git rm -r --cached obj bin`. Confirm with the user before running it.

## Working rules for this repo

- Do not commit or push unless the user asks.
- Do not put secrets, real passwords, or connection strings in code, config files, or logs.
- When you change behaviour the PRD covers, update `PLAN.md`.
- Check the working tree before editing. The user may change files while you work.
