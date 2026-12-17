# LeafLine

LeafLine is an online plant store. Shoppers browse plants, pots, and gardening supplies, put them in a cart, check out through PayPal Sandbox, and track their deliveries. Administrators manage the catalogue, orders, deliveries, and the cities where plants can be delivered.

**Live URL:** not deployed yet.

## What the app does

**Shoppers**
- Sign up, sign in, and sign out. A forgot-password page explains how to get a reset.
- Browse the shop, search, and filter by type, light need, pet safety, indoor/outdoor, and price. Sort by name or price.
- Open a product page with care details (light, watering, pet safety, size) and the delivery cities.
- Add to cart without leaving the page. The cart count and quantities update in place.
- Check out with a delivery address. Plants go only to the cities we serve. Pots and supplies go anywhere.
- Pay through PayPal Sandbox (test money only), then see the order and its delivery status.
- View order history, and track each delivery.

**Administrators**
- Dashboard with product, stock, and order counts.
- Add, edit, activate, and deactivate products. Products are never deleted, so order history stays intact.
- Review orders, change order status (only allowed steps), record delivery status and tracking, and see the full change history.
- Open or close delivery cities.

## Technology

- ASP.NET Core MVC on .NET 11, with Razor views
- Entity Framework Core with PostgreSQL (Npgsql)
- ASP.NET Core Identity for accounts and roles (`Admin`, `Shopper`)
- Bootstrap 5 with a dark theme
- xUnit for tests
- Docker and Docker Compose for running everything together

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL 16 or newer, or Docker Desktop (for Option B)
- PowerShell (Windows), for `run-local.ps1`
- A [PayPal Developer](https://developer.paypal.com) sandbox app, for checkout (optional to start)

## Option A: run locally

1. **Start PostgreSQL** on `localhost:5432`. The `postgres` user must be able to create databases.

2. **Set up settings and the database.** From the project folder, run:

   ```powershell
   .\run-local.ps1
   ```

   The script asks for the database password, an admin account, an optional demo account, and optional PayPal Sandbox keys. Secrets are stored in .NET user secrets, not in the repo. The script then creates the database tables.

3. **Start the app:**

   ```powershell
   dotnet run
   ```

   On first start the app creates the tables and loads the sample catalogue (25 plants, 10 pots and supplies, 6 delivery cities). Open http://localhost:5127. You can also open `LeafLine.sln` in Visual Studio and press F5.

## Option B: run with Docker Compose

1. Copy `.env.example` to `.env` and fill in the values. `POSTGRES_PASSWORD` is required. The PayPal and seed values are optional.

2. Start everything:

   ```powershell
   docker compose up --build
   ```

   The app waits for the database, then creates the tables and loads the sample catalogue on startup.

3. Open http://localhost:8080.

If PostgreSQL is already running on port 5432 on your machine, stop it first, because Compose publishes the database on that port.

## Settings

Secrets are never stored in the repo. For local runs, `run-local.ps1` sets them, or you can set them yourself from the project folder with `dotnet user-secrets`:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=leafline_dev;Username=postgres;Password=<db-password>"
dotnet user-secrets set "Seed:AdminEmail" "<admin-email>"
dotnet user-secrets set "Seed:AdminPassword" "<admin-password>"
dotnet user-secrets set "Seed:DemoCustomerPassword" "<demo-password>"
dotnet user-secrets set "PayPal:ClientId" "<sandbox-client-id>"
dotnet user-secrets set "PayPal:ClientSecret" "<sandbox-client-secret>"
```

To review or remove a setting:

```powershell
dotnet user-secrets list
dotnet user-secrets remove "Seed:DemoCustomerPassword"
```

| Setting | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | PostgreSQL connection (required) |
| `Seed:DemoCustomerPassword` | Creates the demo shopper at startup |
| `Seed:AdminEmail`, `Seed:AdminPassword` | Creates the store admin at startup (set both) |
| `Seed:ResetAdminPassword`, `Seed:ResetDemoCustomerPassword` | Apply a new password to an existing account, once |
| `PayPal:ClientId`, `PayPal:ClientSecret` | PayPal Sandbox credentials |

With Docker, these come from `.env`, using the names in `.env.example`.

## Accounts

| Account | How it is created | Role |
|---|---|---|
| Demo shopper | `Seed:DemoCustomerPassword` | Shopper |
| Store admin | `Seed:AdminEmail` and `Seed:AdminPassword` | Admin |
| Anyone | Sign up on the site | Shopper |

Only admins see the Admin link, and the server blocks other users from admin pages.

If an account already exists with a different password, the new password is not applied automatically. Set `Seed:ResetAdminPassword` or `Seed:ResetDemoCustomerPassword` to `true`, start the app once, then remove the setting.

## Main pages

| Page | Address | Who |
|---|---|---|
| Home | `/` | Everyone |
| Shop | `/Shopping` | Everyone |
| Product details | `/Shopping/Details/{id}` | Everyone |
| Sign in, sign up, forgot password | `/Auth/UserLogin`, `/Auth/UserSignUp`, `/Auth/ForgotPassword` | Everyone |
| Cart | `/Purchase/Cart` | Signed in |
| Checkout | `/Purchase/Checkout` | Signed in |
| My orders | `/Order/ListOrders` | Signed in |
| Order details | `/Order/OrderInfo/{id}` | Signed in, own orders only |
| Delivery tracking | `/Order/DeliveryInfo/{id}` | Signed in, own orders only |
| Contact us | `/Contact` | Everyone (linked from the profile menu when signed in) |
| Admin dashboard | `/Admin` | Admin |
| Contact details (edit) | `/Admin/Contact` | Admin |

The shopping journey is: shop → cart → checkout → PayPal → order details → delivery tracking. Order history is a separate page.

## Running the tests

```powershell
dotnet test tests/LeafLine.Tests
```

If the app is running, add `-p:UseAppHost=false -p:BaseOutputPath="$env:TEMP\leafline-tests-bin\"` so the build avoids the app's locked files. The tests cover the status rules, delivery-city matching, checkout validation, and payment outcomes. They don't need a database.

## Project layout

- `Controllers/`: shop, accounts, cart and checkout, orders, and admin
- `Models/`: database entities and view models
- `Services/`: cart, checkout, order, and stock rules, plus the payment providers
- `Views/`: Razor pages
- `wwwroot/`: styles and scripts (`cart.js` adds to the cart without reloading the page)
- `Data/CatalogueSeeder.cs`: sample products, loaded on startup
- `Data/seed_catalogue.sql`: the same sample data as SQL, for loading by hand with `psql` (optional)
- `Migrations/`: database schema history
- `tests/LeafLine.Tests/`: automated tests
- `CLAUDE.md`, `PLAN.md`, `AUDIT.md`: project rules, plan and progress, and the audit report

## Test checklist

Run these before submitting, and mark each one Pass or Fail.

| # | Check | Result |
|---|---|---|
| 1 | Sign up with a new email, then sign in | Not run |
| 2 | Shop filtered to low light, pet safe, indoor shows matching plants | Not run |
| 3 | Add two products to the cart from the shop page without the page jumping | Not run |
| 4 | Checkout with an empty cart is blocked | Not run |
| 5 | A plant order to a city not on the list is blocked | Not run |
| 6 | Pots and supplies can be delivered to any city | Not run |
| 7 | A PayPal Sandbox payment creates an order and reduces stock | Not run |
| 8 | A cancelled or failed payment creates no paid order and keeps stock | Not run |
| 9 | A shopper cannot open another shopper's order by changing the ID | Not run |
| 10 | A shopper cannot open admin pages by typing the address | Not run |
| 11 | Admin adds a plant and it appears in the shop | Not run |
| 12 | Admin updates order and delivery status, and the shopper sees it | Not run |

## Known limitations

- PayPal Sandbox checkout is wired up but not yet verified end to end.
- Password reset by email is not available. The forgot-password page directs users to the store.
- Email confirmation is not implemented.
- Product photos come from Wikimedia Commons under open licences (see `wwwroot/images/products/CREDITS.md`). Some photos are representative rather than exact product shots, such as the watering can (a museum watering pot), the fertiliser, the potting mix, and the generic stoneware pot. The Cast Iron Plant photo is an illustration.
- Pet-safety values in the sample catalogue are placeholders and should be checked against the ASPCA list.
- Sample prices are in USD, but the product defaults in the admin form still say INR.
- Plant-care reminders, the AI plant doctor, the plant-and-pot combo, reviews, and location autofill are not built yet.
