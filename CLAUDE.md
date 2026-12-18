# CLAUDE.md

Project guidance for Claude Code. Keep this file brief; consult the linked docs only when relevant.

## Project

LeafLine is a solo ASP.NET Core MVC store for plants, pots, and gardening supplies.

- Requirements and binding business rules: `Design/PRD.md` (read relevant sections before changing behavior).
- Progress and next steps: `PLAN.md` (update when feature status changes).
- Stack: .NET 11, MVC/Razor, Identity cookies, EF Core/Npgsql, PostgreSQL, Bootstrap 5, jQuery, custom CSS.
- Tests: `tests/LeafLine.Tests` (xUnit). Build: `dotnet build`. Tests: `dotnet test tests/LeafLine.Tests -p:UseAppHost=false -p:BaseOutputPath="$TEMP/leafline-tests-bin/"`.
- Stock and authorization integration tests require `LEAFLINE_TEST_CONNECTION` pointing to a database whose name contains `test`; otherwise they are skipped.

## Data and security rules

- Use `ConnectionStrings:DefaultConnection` from user-secrets or environment variables. Never commit secrets or log passwords, tokens, or connection strings.
- Never apply migrations or run seed/write operations against a database until the user confirms which database is targeted. Migrations are in `Migrations/`; create with `dotnet ef migrations add <Name>`.
- Public registration creates only the Shopper role. Admin access must be enforced server-side; `AdminController` requires `AppRoles.Admin`. Keep authentication middleware before authorization middleware.
- Protect every state-changing POST with antiforgery validation. Validate and constrain user-supplied filters server-side.
- Use `decimal` for money; prices and totals are INR by default. Order item and address data are snapshots.
- Deactivate products instead of deleting them. Do not hard-delete orders or payments.
- Plants require care/safety attributes; pots and supplies must not receive plant-only fields.
- Escape `%`, `_`, and `\` in search input when using `EF.Functions.ILike` (see `ShoppingController.EscapeLike`).
- For cart concurrency, preserve quantities and stock rules. Diagnose the failed operation; do not suppress or blindly retry concurrency errors.
- Verify payment results with the provider before marking an order paid. Simulated payments are for demos/tests only.
- Do not commit or push unless asked. Check the working tree before editing and preserve unrelated user changes.

## Code map

- `Program.cs`: service registration, middleware, migrations, and startup seeding.
- `Data/`: EF context and catalogue seeding. `Data/MockData.cs` is landing-page copy, not product data.
- `Services/OrderService.cs`: cart, checkout, stock, order, payment-state, and delivery rules.
- `Services/Payments/`: payment provider boundary and implementations.
- Controllers: `AuthController`, `ShoppingController`, `PurchaseController`, `OrderController`, `AdminController`.
- Main layout: `Views/Shared/_Layout.cshtml`; app theme: `wwwroot/css/app-theme.css`.

## Workflow

1. Inspect only the relevant files and current working-tree changes.
2. Make the smallest change that satisfies the request and PRD.
3. Update `PLAN.md` if feature status changes.
4. Run only relevant verification; report what changed, what was checked, and any blocker.
