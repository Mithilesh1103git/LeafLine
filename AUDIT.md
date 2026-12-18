# LeafLine Audit Report

A brief record of the work done on the LeafLine web store, the problems found and fixed, and what is still open. Last updated 2026-12-17.

## 1. Features built

- **Accounts:** sign-up, sign-in, and sign-out. Sign-in errors show on the sign-in page. A forgot-password page explains how to get a reset, since automatic reset emails are not set up. Roles `Admin` and `Shopper` are stored in the database. Public sign-up always assigns `Shopper`.
- **Catalogue:** shop page backed by the database, with search and filters (type, light, pet safety, indoor/outdoor, price, sort). Product detail page with care details and delivery cities. Watering shown on plant cards. Each product has an open-licensed photo, with credits in `wwwroot/images/products/CREDITS.md`.
- **Cart:** saved per shopper in the database. Quantity changes and removal. Add to cart runs in the background, so the page does not jump. Product cards and the product page show the quantity already in the cart. The navbar Cart is a bordered box with its item count in a terracotta circle.
- **Checkout and payment:** address form. Plants are restricted to active delivery cities. Pots and supplies can go anywhere. An order is created as pending, and stock is reserved only after payment succeeds. Checkout uses a payment provider interface. The PayPal Sandbox provider is wired up but not yet verified end to end. The demo simulated provider remains in the code.
- **Orders:** order history page, order detail page, and delivery tracking page. Each shopper sees only their own orders.
- **Contact Us:** public page at `/Contact` showing the support email and phone number. Linked from the profile menu. Admins can change both details at `/Admin/Contact`.
- **Navigation:** the navbar has the LeafLine logo (linking to the shop) on the left. On the right are the Cart box and a profile circle with the user's initials. The profile dropdown lists My orders, Admin (admins only), Privacy, Contact Us, and Sign out, each with an emoji icon. The user's name appears in a separate styled block. The navbar and the menu stay in place while the shop scrolls.
- **Admin:** dashboard, product management (add, edit, activate/deactivate), order list and detail, order status and delivery updates with an audit history, delivery city management, and contact details management.
- **Look and feel:** dark theme across the app, matching the landing and sign-in pages.

## 2. Data and setup

- Migrations created for the cart, delivery city, and status history tables. A later migration, `AddStoreContact`, adds the contact details table. It has been generated but not applied, and the app applies pending migrations at startup. Empty duplicate migrations were removed.
- Startup seeds roles, the six delivery cities, the store contact details (`**x**y**z**`, `1231231231`, only when no row exists), and the demo and admin accounts from user secrets. Reset flags let an existing account's password be changed on purpose.
- The sample catalogue is in `Data/CatalogueSeeder.cs`. It loads at startup after migrations, adds only missing products, and fills in product photos where they are empty. The same data is kept as `Data/seed_catalogue.sql` for loading by hand. Prices are in USD, converted from INR at an assumed rate of about 83 to 1. Pet-safety values are placeholders and need checking.
- Product photos: 34 photos from Wikimedia Commons, each checked for an open licence (CC0, public domain, CC BY, or CC BY-SA). The ceramic watering can uses a museum watering pot photo, which is representative rather than an exact product shot.
- `run-local.ps1` sets up local secrets (typed at prompts, not stored in the file), offers to reset the admin password, removes unused settings, and applies migrations.

## 3. Security and correctness fixes

- **Authorization:** `UseAuthentication()` added to the pipeline. Admin pages are restricted to the Admin role. Cart, checkout, and order pages require sign-in.
- **Stale login cookies:** a request check signs out any cookie whose user no longer exists. It returns a 401 to ajax calls and redirects other requests to sign-in. The cart code also refuses to create a cart for a missing user. The foreign key to `AspNetUsers` is kept.
- **Hardcoded credentials removed:** the demo password was removed from code. Seeding now reads passwords from configuration.
- **Sign-out:** uses a POST with an anti-forgery token, so another site cannot sign users out.
- **Sign-in errors:** a failed sign-in rendered a blank view. It now renders the sign-in page with the error.
- **Startup build error:** a stray line in `Program.cs` stopped the app from building. Removed.
- **Admin and demo passwords:** the seeders never updated an existing account's password, which locked users out after a settings change. Startup now warns about a mismatch, and an explicit reset flag applies the configured password.
- **Forgot password:** the link pointed to a controller that does not exist. It now opens a page.
- **Update quantity bug:** an unloaded navigation property caused a null reference error. The query now includes the cart.
- **Cart item and order item keys:** pre-set GUID keys made EF issue updates instead of inserts. Those keys are now generated by EF.
- **Double payment return:** the payment result is claimed with a conditional update, so stock cannot be reserved twice.
- **Payment decline path:** uses the same claim, so a late "failed" result cannot overwrite a paid order.
- **Sticky navbar:** the sticky setting was on the navbar, which sits inside a header that only holds the navbar, so it could not stick. It is now on the header.
- **Secrets in repo:** real values were found in `.env.example`. They were replaced with placeholders. The values remain in git history and must be rotated.
- **Git remote:** a personal access token was stored in the remote URL. The remote was changed to the plain URL. The token must be revoked on GitHub.

## 4. Cleanup

- Removed the blank template views (`Views/Auth/Login.cshtml` was restored with real content and `UserLogin.cshtml` removed), an unused validation partial, an empty class, two empty migrations, the Copilot instructions file, and an IDE settings file.
- Added `LeafLine.sln` so Visual Studio shows the test project. The solution contains both projects.
- README rewritten to cover the full scope, both ways to run the app, settings, accounts, pages, tests, and known limitations.

## 5. Testing

- xUnit test project at `tests/LeafLine.Tests` with 37 passing tests. They cover order and delivery status rules, delivery city matching, checkout validation, and the simulated payment outcomes.
- The test project is in `LeafLine.sln` and excluded from the web app build.
- No integration tests yet. Access control, the payment flow, and stock rules need a PostgreSQL test database.
- The 12-item test checklist in the README has not been run.
- The solution builds with 0 warnings and 0 errors after each change. Most UI changes have not been checked in a browser.

## 6. Repository and documentation

- `CLAUDE.md` (project rules, build and test commands), `PLAN.md` (plan and progress log), `README.md` (setup and scope), `AUDIT.md` (this report), `logs/` (session exports, tracked), and `LeafLine.sln`.
- `.gitignore` updated so `logs/` is tracked.

## 7. Open items

- **Rotate exposed credentials:** PayPal Sandbox secret, admin and demo passwords, database password, and the GitHub token.
- **Pending migration:** `AddStoreContact` will be applied at the next startup. Decide whether automatic migrations should stay, since CLAUDE.md says migrations are not applied automatically.
- **Cart concurrency:** `AddToCartAsync` should retry on a write conflict instead of failing. Not yet applied.
- **Browser verification:** the flows and the recent UI changes have not been clicked through against a migrated database.
- **PayPal Sandbox:** checkout is wired up but not verified end to end.
- **Photos:** the Cast Iron Plant photo is an illustration. The fertiliser, potting mix, and generic stoneware pot photos are representative rather than exact products. CC BY and CC BY-SA credits are in the credits file but not shown on the site.
- **Contact link visibility:** the Contact Us link is only in the profile menu, so signed-out visitors cannot find it from the navbar.
- **Currency defaults:** model and admin form defaults are still INR, while the seed data is USD.
- **Email:** password reset by email and email confirmation are not implemented.
- **Tracked build output:** `obj/` and `bin/` may still be tracked in git.
- **Console logging:** sign-in writes the user's email to the console.
- **Other ideas from the brief:** plant-care reminders, AI plant doctor, plant-and-pot combo, reviews, and location autofill are not built.
