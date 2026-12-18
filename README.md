# LeafLine

LeafLine is an online plant store. Shoppers browse plants, pots, and gardening supplies, put them in a cart, check out through PayPal Sandbox, and track their deliveries. Administrators manage the catalogue, orders, deliveries, and the cities where plants can be delivered.

**Live URL:** https://leafline-web-latest.onrender.com/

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

## Beyond the minimum brief

- **Admin area:** dashboard, product management, order and delivery management with an audit history, delivery city management, contact details editing, and password reset links for users.
- **Stock safety:** stock is reserved only after payment succeeds, using conditional updates that cannot go negative. Orders with no stock left go to review.
- **Payments:** PayPal Sandbox with server-side capture and checks on the amount, currency, and order reference.
- **Shopper experience:** add to cart without reloading the page, quantities shown on product cards, a cart count badge, a profile menu, and a fixed-answer help panel.
- **Contact and guide:** a Contact Us page driven by admin-editable details, a shopper guide, and a privacy policy page.
- **Product photos:** 34 openly licensed photos from Wikimedia Commons, with credits in `wwwroot/images/products/CREDITS.md`.
- **Security:** role-based access checked on the server, one-time reset links, sign-out by POST, and stale sign-in cookies are cleared automatically.
- **Hosting:** Docker and Docker Compose setup, and the app is deployed on Render.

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

This runs 59 tests. Rules, validation, and payment handling need no database. The stock and access tests need a PostgreSQL database whose name contains `test`. Set it for the session, then run the tests again:

```powershell
$env:LEAFLINE_TEST_CONNECTION = "Host=localhost;Port=5432;Database=leafline_tests;Username=postgres;Password=<db-password>"
dotnet test tests/LeafLine.Tests
```

Without that variable the database tests are reported as skipped, and the reason is shown. The tests refuse to run against any database whose name does not contain `test`.

If the app is running, add `-p:UseAppHost=false -p:BaseOutputPath="$env:TEMP\leafline-tests-bin\"` so the build avoids the app's locked files.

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

Each check below is backed by automated tests, which passed on 18 December 2026 against a clean PostgreSQL database (`leafline_tests`). The evidence column gives the test names in `tests/LeafLine.Tests`.

| # | Check | Result | Evidence |
|---|---|---|---|
| 1 | An empty cart cannot be checked out | Pass | `CheckoutValidationTests.An_empty_cart_cannot_be_checked_out` |
| 2 | A plant order to a city that is not listed is blocked, while pots and supplies can go to any city | Pass | `A_plant_cannot_be_sent_to_a_city_that_is_not_listed`, `Pots_and_supplies_can_be_sent_anywhere` |
| 3 | A successful payment creates a paid order, a delivery record, and reduces stock by the ordered quantity | Pass | `Successful_payment_takes_the_ordered_quantity_from_stock` |
| 4 | A cancelled or failed payment creates no paid order and leaves stock unchanged | Pass | `Cancelled_payment_leaves_stock_and_cart_unchanged`, `Failed_payment_leaves_stock_unchanged` |
| 5 | A repeated payment return does not reduce stock twice | Pass | `Repeated_success_return_takes_stock_only_once` |
| 6 | If stock runs out during payment, the order goes to review and stock never goes below zero | Pass | `Stock_sold_out_before_payment_goes_to_review_and_never_goes_negative` |
| 7 | A shopper cannot add more items than are in stock | Pass | `Shopper_cannot_add_more_than_the_stock_available` |
| 8 | Cancelling a paid order returns its stock | Pass | `Cancelling_a_paid_order_gives_its_stock_back` |
| 9 | A signed-out visitor is sent to sign-in, and a shopper cannot open another shopper's order by changing the ID | Pass | `Anonymous_visitor_is_sent_to_sign_in_for_the_cart`, `Shopper_cannot_open_another_shoppers_order_by_changing_the_id` |
| 10 | A shopper cannot open admin pages, while an admin can | Pass | `Shopper_cannot_open_admin_pages`, `Admin_can_open_admin_pages` |

**Payment (supporting evidence):** the PayPal Sandbox credentials were checked with a token request, which succeeded. PayPal's answers for success, cancel, decline, an unapproved order, and a mismatched amount are tested in `PayPalPaymentTests`.

**Still to check by hand:** sign-up and sign-in in a browser, the shop filters on screen, approving a test payment on PayPal's sandbox page, and the admin adding a plant and seeing it in the shop. The live URL responds with HTTP 200. It should also be opened in a private window to confirm.

## Known limitations

- PayPal Sandbox: the credentials work, and the answers are tested with a fake responder. A real approval on PayPal's sandbox page has not been done by hand yet.
- Password reset by email is not available. The forgot-password page directs users to the store.
- Email confirmation is not implemented.
- Product photos come from Wikimedia Commons under open licences (see `wwwroot/images/products/CREDITS.md`). Some photos are representative rather than exact product shots, such as the watering can (a museum watering pot), the fertiliser, the potting mix, and the generic stoneware pot. The Cast Iron Plant photo is an illustration.
- Sample prices are in USD, but the product defaults in the admin form still say INR.
- Plant-care reminders, the AI plant doctor, the plant-and-pot combo, reviews, and location autofill are not built yet.
