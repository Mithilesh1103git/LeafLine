# LeafLine - Project Plan

## 1. Project overview

LeafLine is a web application for browsing and purchasing gardening products. Customers can discover products, manage a cart, place orders, and follow delivery progress. Administrators manage the catalogue, orders, and deliveries.

This is a solo project for the Masai + IIT Patna AI Residency 2026 mid-term evaluation. Prioritize a complete, reliable core shopping flow before optional enhancements.

## 2. Product scope

### Customer experience

- Public landing page that explains LeafLine and directs visitors to sign in or register.
- Registration, sign-in, sign-out, and protected customer pages.
- Product catalogue with product details.
- Search and filters.
- Cart with quantity changes and item removal.
- Checkout using PayPal Sandbox.
- Order history and order details.
- Delivery status and tracking view.
- Optional support chatbot as a floating button, if time allows.

### Admin experience

- Product catalogue create, read, update, and delete.
- Order viewing and status management.
- Delivery creation and status management.
- Admin-only access to management pages.

## 3. Technical decisions

- **Web framework:** ASP.NET Core MVC with Razor views (CSHTML).
- **Authentication:** ASP.NET Core Identity, using cookie authentication.
- **ORM:** Entity Framework Core.
- **Database:** PostgreSQL, accessed through the Npgsql EF Core provider.
- **Database context:** ApplicationDbContext.
- **User type:** ApplicationUser : IdentityUser.
- **Payments:** PayPal Sandbox for development/evaluation.
- **UI direction:** Dark landing/auth visual direction established; reuse a consistent application-wide design system.

Keep credentials out of source control. Use User Secrets locally and deployment environment secrets in production.

## 4. Current implementation snapshot

Status below reflects our design discussions and the build/database logs shared so far. Confirm each item against the LeafLine repository before treating it as complete.

### Completed or confirmed in shared logs

- Selected ASP.NET Core MVC + Identity + EF Core + PostgreSQL/Npgsql.
- A development app builds and starts at http://localhost:5127.
- EF Core is communicating with PostgreSQL.
- Identity migrations were applied successfully; the log included Done.
- The database has an AspNetUsers table and the Identity user lookup query runs.
- A development seeder is called at application startup and attempts to create a demo user.
- Landing and sign-in page layouts and their view-model approach have been discussed.

### Added in later sessions (2026-12-15; builds with 0 warnings and 0 errors, not yet run against the database)

- Middleware order is routing, then `UseAuthentication()`, then `UseAuthorization()` (`Program.cs`).
- Cookie login redirects: unauthenticated users go to `/Auth/UserLogin`; denied users go to `/Home/Index`.
- Demo seeder runs only when `Seed:DemoCustomerPassword` is set. No password is hardcoded. The password goes to `UserManager.CreateAsync`, so no plaintext password is stored.
- Name and EmailID are still populated by the seeder, so the Phase 1 blocker above is unchanged until a database run confirms it.
- Sign-up page at `/Auth/UserSignUp`: server validation, duplicate-email handling, and sign-in after creating the account.
- Roles `Admin` and `Shopper` are seeded at startup. Sign-up assigns `Shopper`. The admin account is created from `Seed:AdminEmail` and `Seed:AdminPassword`.
- Sign-in redirects to the shopping page (`/Shopping`). A local `ReturnUrl` is still honoured.
- Shopping page (`/Shopping`): reads active products from PostgreSQL through EF Core. Filters are search, type, light, pet safety, indoor/outdoor, price range, and sort. Filters are validated on the server.
- Admin area (`[Authorize(Roles = "Admin")]`): dashboard, product list including inactive products, add and edit forms with plant-field validation, and activate/deactivate. Products are never deleted.
- Dark theme applied to the main app, matching the landing and sign-in pages.
- Repository: `CLAUDE.md` added, and `logs/` is tracked in git (`.gitignore` updated).

### Open issues found in this session

- Catalogue seed is in `Data/CatalogueSeeder.cs` (converted from the old SQL file). It runs at startup after migrations and adds only missing products: 25 plants, 5 pots, 5 supplies. Delivery cities are seeded by `DbSeeder`. Not yet run against a database, and the pet-safety values need checking against the ASPCA list.
- Checkout, cart, orders, delivery status, delivery-city management, and PayPal Sandbox are not built.
- Sign-in logs the user's email to the console.
- The "Forgot password?" link points to a non-existent `Account` controller.
- Email confirmation is not implemented.
- `obj/` and `bin/` are tracked in git despite `.gitignore`.
- Placeholder controllers remain: `OrderController`, `PurchaseController`.
- Section 2 lists admin product **delete**, but the PRD says products are deactivated, not deleted, to keep order history. The admin area follows the PRD.

### Current blocker

The demo user insert fails because the database schema currently requires custom AspNetUsers columns that the seeder did not populate. The shared logs first reported a null Name, then a null EmailID.

**Next action:** choose one of these paths, then keep the model, migration, and seeder consistent:

1. **Quick unblock:** populate Name, EmailID, and any other required custom fields in the demo ApplicationUser initializer.
2. **Cleaner Identity model:** use Identity's built-in Email instead of a duplicate EmailID, remove redundant custom fields that are not needed, and create/apply an EF migration to update the schema.

Do not store a plaintext Password property. Let UserManager.CreateAsync(user, password) generate and save the Identity password hash.

The app also logged an HTTPS redirection warning because its active launch profile only listened on HTTP. Configure a local HTTPS profile or disable HTTPS redirection during intentional HTTP-only development.

## 5. Delivery plan

### Phase 1 - Stabilize the foundation and authentication

- Confirm installed package versions are compatible with the target .NET and EF Core versions.
- Confirm ApplicationDbContext inherits from IdentityDbContext<ApplicationUser>.
- Register the context with UseNpgsql and register Identity's EF stores in Program.cs.
- Keep the connection string in User Secrets locally.
- Ensure middleware order is routing, authentication, authorization, then endpoint mapping.
- Resolve the Name/EmailID required-column mismatch.
- Verify demo-user creation, registration, login, wrong-password handling, logout, and protected-page redirects.
- Configure HTTPS for local development or document the HTTP-only setup.

**Exit criteria:** a user can be created, stored by Identity, sign in, sign out, and reach a page protected with [Authorize].

### Phase 2 - Product catalogue

- Finalize the Product model and validation rules.
- Add product migrations and seed a small, realistic sample catalogue.
- Build catalogue listing and product detail pages.
- Implement search, category/price filters, and useful empty states.
- Add admin-only product CRUD.

**Exit criteria:** visitors can find and view products; admins can maintain the catalogue.

### Phase 3 - Cart and checkout

- Add cart item persistence or session/cart storage appropriate to the project scope.
- Support quantity updates, removal, and calculated totals.
- Validate stock and prices on the server at checkout.
- Integrate PayPal Sandbox and handle success, cancellation, and payment failure.
- Create an order only after the payment flow is verified; avoid trusting totals sent by the browser.

**Exit criteria:** a customer can complete a sandbox purchase and see a corresponding order.

### Phase 4 - Orders and delivery

- Finalize Order, OrderItem, and Delivery relationships.
- Build customer order history and order detail pages.
- Build delivery status/tracking view.
- Add admin order and delivery management.
- Define allowed status transitions and record status changes.

**Exit criteria:** an admin can update an order/delivery and the customer can see the latest status.

### Phase 5 - Optional support chatbot

- Add only after the core customer and admin flows work.
- Define its support scope and provide safe fallback/escalation when it cannot answer.
- Keep it visually accessible as a floating button and test mobile layouts.

**Exit criteria:** the chatbot answers a small set of project-relevant questions without blocking shopping flows.

### Phase 6 - Evaluation readiness

- Walk through the complete customer journey and admin journey.
- Validate forms, authorization boundaries, error states, and responsive layouts.
- Verify database migrations on a clean development database.
- Prepare demo accounts and sample data without exposing secrets.
- Review the final implementation and demo against the course evaluation brief.
- Prepare a short explanation of architecture, key decisions, limitations, and future work.

## 6. Suggested core data model

- **ApplicationUser:** derives from IdentityUser; add only needed profile fields such as first and last name.
- **Product:** name, description, category, price, stock quantity, image reference, active flag, and timestamps.
- **Order:** customer reference, order number, created time, subtotal/total, payment state, and order state.
- **OrderItem:** order reference, product reference, quantity, and unit-price snapshot at purchase time.
- **Delivery:** order reference, carrier/tracking reference if applicable, delivery state, and updated timestamps.

Use decimal values for money. Snapshot product names/prices into order items so historical orders remain understandable if catalogue details change.

## 7. Engineering conventions

- Keep database access and business rules out of CSHTML views.
- Use view models for forms; validate server-side even when client validation is enabled.
- Use UserManager and SignInManager for account operations; never write passwords directly to SQL.
- Protect state-changing MVC forms with anti-forgery validation.
- Use [Authorize] for signed-in customer areas and role/policy authorization for admin areas.
- Keep payment credentials and database passwords out of source control.
- Add a migration whenever the EF model changes, then apply it to the intended database.
- Prefer clear service/controller responsibilities and useful error messages.
- Defer optional AI/chatbot work until the shopping, payment, order, and delivery flows are stable.

## 8. Immediate next steps

1. Open the LeafLine project and check ApplicationUser, ApplicationDbContext, the seeder, and the latest migration.
2. Decide whether to keep Name and EmailID or remove redundant fields and migrate the schema.
3. Re-run the development seeder and confirm the demo account appears in AspNetUsers.
4. Test the login page with the demo account, an incorrect password, and logout.
5. Protect one customer route with [Authorize] and verify the redirect behavior.
6. Start the Product and Order domain models and the catalogue flow.

## 9. Progress log

### 2026-12-15

- Auth: added `UseAuthentication()`, cookie login and access-denied paths, sign-up page, and login redirect to the shopping page.
- Seeding: demo customer seeded only from configuration. Roles and an admin account are seeded from configuration.
- Catalogue: shopping page with server-validated filters, backed by EF Core.
- Admin: dashboard, product management, and role-based access.
- UI: dark theme across the main app.
- Repo: `CLAUDE.md`, this plan, `logs/` tracked in git.
- Verification: each change built with 0 warnings and 0 errors. Not yet run against the database or in a browser.

**Next steps, in order:**

1. Run the app against a clean database. Confirm the demo account, admin account, sign-up, login, the admin area, and the shopping filters.
2. Add a seeder for products (at least 25 plants and 10 pots or supplies) and delivery cities (at least 6).
3. Resolve the Name/EmailID schema question in section 4, then add a migration if the model changes.
4. Add the cart, then the product detail page, then checkout with a simulated payment path.
5. Add order history, delivery status, and admin order and delivery management.
6. Add PayPal Sandbox.

### 2026-12-15 (purchase journey)

- Journey: shopping → cart → checkout → payment → order info → delivery info. Order list is a separate history page.
- Cart: persistent per shopper. Quantity limits and stock are checked on the server. Add-to-cart is on the shopping page.
- Checkout: address form. Plants are restricted to active delivery cities. Pots and supplies can go anywhere. Six cities are seeded.
- Payment: `IPaymentProvider` boundary. `PayPalPaymentProvider` (PayPal Sandbox) is registered. The server creates the PayPal order from the stored total, and the return handler captures it and checks the reference, amount, currency, and capture status before the order is marked paid. The simulated provider class remains in the code but is no longer registered.
- Stock: reserved only after payment succeeds, using a conditional update that can't go below zero. A paid order with no stock goes to `NeedsReview` for an administrator.
- Order info and delivery info pages. Delivery is reached from order info and from each card on the order list.
- Admin: order list and detail. Status changes follow allowed transitions and are recorded in an audit history. Cancelling restores stock. Delivery status and tracking can be updated. Delivery cities can be added, opened, and closed.
- Migration `AddCartCitiesAndStatusHistory` adds Carts, CartItems, DeliveryCities, and OrderStatusChanges, and a unique index on order numbers.
- Verification: builds with 0 warnings and 0 errors. Not yet run against the database or in a browser.

### 2026-12-17 (shopping flow fix)

- Add to cart stays on the page the shopper was browsing (shop or product page), with a confirmation and a "View cart" button. The cart opens from the navbar when the shopper is ready.
- The navbar Cart link shows the number of items in the cart.
- Add to cart on the shop and product pages runs in the background (`wwwroot/js/cart.js`). The page does not reload, so the scroll position stays put. The product card and navbar count update in place. Without JavaScript, the form still works with a normal post.
- Product cards and the product page show "In your cart: N" for signed-in shoppers.

**Known gaps:**

- PayPal Sandbox is wired up but not yet verified end to end. Approve, cancel, and decline paths still need a test with sandbox credentials.
- Currency: products and orders default to USD. PayPal Sandbox rejected INR with CURRENCY_NOT_SUPPORTED (HTTP 422). Existing INR products and orders in the database still need their currency and prices updated.
- Each PayPal call fetches a new access token. Caching the token would reduce calls.
- No product seed data yet, so there is nothing to add to the cart until products are added in the admin area.
- Admin order actions depend on the order and delivery statuses being maintained separately. Delivered on the order does not update the delivery, and the reverse also holds.

### 2026-12-18 (evaluation readiness)

- Cart writes retry after a write conflict instead of failing (OrderService.RunCartWriteAsync).
- Clean PostgreSQL check: migrations applied, startup seeding ran (25 plants, 5 pots, 5 supplies, 6 cities, contact row, roles, admin and demo accounts when started in Development). The app starts without errors.
- Tests: 59 in total. 44 need no database (rules, validation, PayPal outcome handling). 15 need LEAFLINE_TEST_CONNECTION: stock decrement and restock, and shopper/admin access. All 59 pass against the test database.
- PayPal Sandbox credentials confirmed with a token request. Success, cancel, decline, and mismatch handling tested with a fake responder. A real approval on the sandbox page is still to be done by hand.
- README test checklist: 10 checks, each backed by a passing test. Hand checks listed separately.

### 2026-12-18 (fixed help panel)

- Added a floating help button for signed-in shoppers. It opens a fixed FAQ panel with delivery, payment, plant care, and order tracking questions. Answers come from the PRD and existing behaviour only. No AI, external service, or order data. Includes a Contact support link to the existing contact page.
- Keyboard: Enter or Space opens and answers; Escape closes; focus moves in on open, returns to the button on close, and Tab stays inside the panel.
- Not yet checked in a browser.
