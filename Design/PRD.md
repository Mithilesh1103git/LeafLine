# LeafLine — Product Requirements Document

**Version:** 1.0  
**Product type:** Solo course project  
**Status:** Draft for implementation  
**Primary stack:** ASP.NET Core MVC, EF Core, ASP.NET Core Identity, PostgreSQL  
**Payment integration:** PayPal Sandbox  
**Primary users:** Shoppers and store administrators

## 1. Product summary

LeafLine is a web store for plants, pots, and gardening supplies. Shoppers can discover products, filter plants by care and suitability, place an order, and follow its delivery status. Store administrators manage the catalog, orders, delivery areas, and fulfillment status.

The product’s defining business rule is that **plants can only be delivered to supported cities**, while pots and supplies can be delivered anywhere.

## 2. Problem and opportunity

People choosing plants need more than a product name and price. They need to know whether a plant suits their home, light conditions, pets, and care routine. They also need clear delivery eligibility before checkout.

LeafLine will make those details easy to find while giving the store a simple way to manage products, stock, orders, and deliveries.

## 3. Goals

- Provide a complete shopper journey from catalog browsing to order tracking.
- Help shoppers find plants using care and suitability filters.
- Enforce plant delivery-city restrictions during checkout.
- Keep product stock accurate when orders are paid.
- Provide secure account and admin access.
- Deliver a polished, publicly accessible project that can be demonstrated against the course rubric.

## 4. Non-goals for the first release

- Real-money transactions or live PayPal payments.
- Real carrier integrations or automatic shipment tracking.
- Multiple sellers or a marketplace.
- Advanced promotions, loyalty points, or subscriptions.
- AI-generated plant diagnoses or review summaries as part of the required MVP.
- Native mobile applications.
- Hard deletion of order or payment history.

## 5. Users and permissions

### Shopper

A shopper can:

- Browse and search the product catalog.
- View product and plant-care details.
- Create an account, sign in, and sign out.
- Manage their own cart.
- Place an order using PayPal Sandbox.
- View their own order and delivery history.
- Use the optional support chatbot if it is implemented.

### Administrator

An administrator can:

- Create, view, edit, and deactivate products.
- Manage supported plant-delivery cities.
- View orders and update order statuses.
- Create or update delivery records, including status and tracking details.
- Access administrative functions that are unavailable to shoppers.

### Authorization requirements

- Shopper and administrator roles must be stored and enforced server-side.
- Only administrators can access admin pages or perform admin actions.
- A shopper can only read their own cart, orders, and delivery details.
- Hiding a link in the interface is not sufficient authorization; every protected request must be checked.

## 6. Scope and priority

### P0 — Required MVP

- Landing page and product catalog.
- Signup, login, logout, shopper and administrator roles.
- Database-backed product and plant-care information.
- Search and required filters.
- Product detail pages.
- Per-user persistent cart.
- Checkout with PayPal Sandbox.
- Plant delivery-city validation.
- Order creation and stock adjustment after successful payment.
- Shopper order history and delivery status.
- Admin product, order, delivery, and city management.
- Public deployment and course submission materials.

### P1 — Quality and usability

- Responsive layout for desktop and mobile.
- Clear loading, empty, confirmation, and error states.
- Sorting, stock indicators, and delivery-eligibility messaging.
- Helpful validation for forms and checkout.
- Better catalog imagery and visual polish.

### P2 — Optional enhancement

- Floating support-chat button that expands into a chat panel.
- Plant-care guidance and answers to common store questions.
- Escalation guidance directing the shopper to the store for uncertain or serious plant problems.

The chatbot must be clearly labeled as AI-assisted and should not present uncertain suggestions as guaranteed diagnoses.

## 7. Functional requirements

### 7.1 Landing page

- Introduce LeafLine and its plant and gardening catalog.
- Provide clear paths to browse plants, pots, and supplies.
- Feature selected products or categories.
- Show a clear entry point to search or browse the catalog.

### 7.2 Accounts and authentication

- A visitor can register with the required account details and a password.
- A registered user can sign in and sign out.
- Invalid credentials and invalid form entries produce clear messages.
- Checkout, cart persistence, order history, and delivery details require authentication.
- New public registrations receive the shopper role by default.
- Administrator access is granted only through a controlled seed/setup process, never by public signup.

### 7.3 Catalog and product details

- Catalog products must be retrieved from PostgreSQL through EF Core.
- The store must start with at least **25 plants** and **10 pots or supplies**.
- A product must include name, type, description, price, image, stock quantity, and active status.
- A plant must additionally include:
  - Light need: low, medium, or bright.
  - Watering guidance.
  - Pet-safe status.
  - Indoor or outdoor suitability.
  - Size.
- Product pages display relevant details, price, stock status, and delivery information.
- Inactive products are not purchasable.

### 7.4 Search, filters, and sorting

- Shoppers can search by product name and description.
- Plant filters include light need, pet safety, indoor/outdoor suitability, and price.
- Filters can be combined.
- Product type filters allow shoppers to browse plants, pots, and supplies.
- Filtering must use server-validated values and return useful empty results when no products match.

### 7.5 Cart

- A signed-in shopper’s cart is stored in PostgreSQL and associated with that shopper.
- Shoppers can add products, change quantities, and remove items.
- Cart totals are calculated from current server-side product prices.
- The server rejects invalid quantities, inactive products, and quantities above available stock.
- A cart remains available to its owner across sessions.
- An empty cart cannot proceed to checkout.

### 7.6 Checkout and payment

- Checkout collects the delivery recipient and address, including city and postal code.
- The server validates all cart items, current prices, available stock, and delivery eligibility before payment.
- If any plant in the cart cannot be delivered to the selected city, checkout is blocked with a clear explanation.
- Pots and supplies are not subject to the plant-city restriction.
- PayPal Sandbox is used for test payments only; no real payment credentials or production transactions are in scope.
- PayPal order creation and capture must be handled by the server. A browser redirect alone does not count as proof of payment.
- The application records payment state and prevents duplicate order creation if a payment callback or request is repeated.
- An order becomes paid/placed only after successful sandbox payment confirmation.
- After successful payment, stock is decremented with a database-safe operation that cannot reduce stock below zero.
- If payment is cancelled or fails, no paid order is created and stock is not permanently decremented.
- If payment succeeds but stock becomes unavailable due to a concurrent purchase, the order is flagged for administrator resolution rather than silently over-selling.

PayPal documents a server-side create-and-capture flow and Sandbox testing. [PayPal Standard Checkout](https://developer.paypal.com/docs/checkout), [PayPal Sandbox testing](https://developer.paypal.com/sandbox-testing/overview/).

### 7.7 Orders and order history

- A successful checkout creates an order and immutable order-item snapshots.
- Each order records the buyer, delivery address, item names, item quantities, item prices, totals, payment reference, and timestamps.
- Shoppers can view a list of their own orders and open an order detail page.
- Shoppers cannot access another user’s order by changing an identifier in a URL or request.
- Orders are retained for history; cancellation changes order status instead of deleting the order.

### 7.8 Delivery status

- A delivery record is created for a successfully placed order.
- The shopper can view the delivery status from order history or an order detail page.
- Initial statuses:
  - Order placed
  - Preparing
  - Shipped
  - Delivered
  - Cancelled
- Administrators can update the status and optional tracking reference.
- Status changes record a timestamp and the administrator who made the change.
- The first release uses manual status updates; carrier APIs and live location tracking are not required.

### 7.9 Administrator management

#### Product management

- Administrators can create, view, and edit plants, pots, and supplies.
- Product forms validate required fields, type-specific plant fields, valid prices, and non-negative stock.
- Administrators can deactivate a product without deleting historical order data.
- A newly created active product appears in the storefront.

#### Order management

- Administrators can view and search orders.
- Administrators can inspect order items, delivery address, payment status, and order status.
- Administrators can update fulfillment status and cancel eligible orders.
- Changes must preserve an audit-friendly history of order and delivery status changes.

#### Delivery-city management

- Administrators can add, view, edit, and deactivate plant-delivery cities.
- The seed catalog must contain at least **six supported plant-delivery cities**.
- A deactivated city cannot be selected for new plant orders.
- Existing orders retain their original delivery address and history.

#### Delivery management

- Administrators can view deliveries, update their status, and record a tracking reference.
- Delivery updates are reflected in the shopper’s order detail page.

### 7.10 Optional support chatbot

If included after the P0 scope:

- A fixed support button appears at the lower-right of the storefront.
- Selecting it expands a chat panel; closing it returns to the floating button.
- The bot answers basic store, product, and plant-care questions.
- It can suggest relevant LeafLine products using the catalog.
- It does not access private order information unless the shopper is authenticated and the request is explicitly scoped to that shopper.
- It does not make purchases, change orders, or promise medical-grade plant diagnoses.
- If AI is unavailable, the catalog and checkout remain usable.

## 8. Business rules

1. Plant delivery is allowed only to active cities configured in the delivery-city list.
2. Pots and supplies can be delivered to any entered city.
3. In a mixed cart, plant restrictions still apply to the destination.
4. Stock must never become negative.
5. Prices and stock are checked again on the server at checkout.
6. A paid order has a fixed snapshot of the purchased item names, quantities, and prices.
7. Only successful payment confirmation can transition an order into paid/placed status.
8. Shopper and administrator permissions are checked server-side.
9. Orders and payment records are not hard-deleted.
10. Public signup can never assign the administrator role.

## 9. Core user journeys

### Shopper purchase journey

1. Visit landing page.
2. Browse or search the catalog.
3. Filter plants by required care and suitability attributes.
4. Open a product page and review care, stock, and delivery details.
5. Sign up or sign in if not already authenticated.
6. Add products to the cart and adjust quantities.
7. Enter delivery address.
8. Receive a clear error if a plant cannot be delivered to the selected city.
9. Complete payment in PayPal Sandbox.
10. See order confirmation and find the order in order history.
11. Follow delivery status updates.

### Administrator product journey

1. Sign in with an administrator account.
2. Open product management.
3. Add a plant or supply with valid fields and stock.
4. Save the product.
5. Confirm it appears in the storefront and can be filtered appropriately.

### Administrator fulfillment journey

1. Open the order queue.
2. Review payment and order details.
3. Move the order through fulfillment statuses.
4. Add tracking information when shipped.
5. Confirm the shopper sees the updated status.

## 10. Data model (logical)

The implementation may choose exact names and normalization, but must support these concepts:

- **User / Identity user:** account identity, role, and profile details.
- **Product:** shared product information, type, price, stock, image, and active status.
- **Plant details:** light, watering, pet-safe, indoor/outdoor, and size attributes for plant products.
- **Delivery city:** supported plant-delivery city and active status.
- **Cart:** owner and current state.
- **Cart item:** product, quantity, and cart association.
- **Order:** buyer, address snapshot, payment state, order state, and totals.
- **Order item:** immutable product-name, price, and quantity snapshot.
- **Delivery:** order association, status, optional tracking reference, and timestamps.
- **Status history:** optional but recommended log of order and delivery changes.
- **Payment record:** provider reference, amount, currency, and payment state; never store card details.

Use PostgreSQL relational constraints and EF Core to represent ownership and product/order relationships. Seed administrator access securely through environment configuration or a controlled management command.

## 11. Non-functional requirements

### Security

- Use ASP.NET Core Identity password handling and cookie authentication.
- Enforce role and ownership authorization on the server.
- Protect state-changing forms from cross-site request forgery.
- Validate and normalize user input on the server.
- Keep PayPal credentials and database connection strings in environment or deployment secrets.
- Never commit keys, passwords, or production credentials.
- Verify PayPal payment status server-side; make payment notifications idempotent.

### Reliability and data consistency

- Use database transactions or equivalent safe operations for order creation and stock updates.
- Do not fulfill unpaid or failed-payment orders.
- Handle repeated payment callbacks without duplicate orders or stock decrements.
- Preserve historical product and order details when catalog entries change.

### Usability and accessibility

- Support common desktop and mobile viewport sizes.
- Use clear labels, keyboard-accessible controls, visible focus, and readable error messages.
- Clearly distinguish unavailable products, low stock, and unsupported delivery cities.
- Keep the purchase path understandable without requiring technical knowledge.

### Performance

- Keep catalog pages responsive with seeded project-sized data.
- Paginate or limit results if the catalog grows.
- Avoid loading unnecessary product images or order details.

## 12. Success criteria

The project is successful when:

- A shopper can register, sign in, browse, filter, and view products.
- The catalog contains at least 25 plants and 10 pots or supplies.
- Plant details and required filters work.
- The plant-delivery list contains at least six cities.
- A shopper can filter to low-light, pet-safe indoor plants.
- A plant order to an unsupported city is blocked.
- Pots and supplies remain deliverable to any entered city.
- A successful Sandbox payment creates an order and reduces stock.
- A failed or cancelled payment does not create a paid order or permanently reduce stock.
- A shopper sees their own order and delivery status but cannot access another shopper’s order.
- An administrator can add a plant and see it appear in the storefront.
- An administrator can manage orders, delivery status, and supported cities.
- The live application works in a private browsing window.

## 13. Risks and mitigations

| Risk | Mitigation |
|---|---|
| Payment integration consumes time | Build the full checkout path around a payment service interface; complete core order and stock behavior before PayPal Sandbox integration. |
| Sandbox callback or deployment setup delays final demo | Deploy early and test the hosted payment flow; retain a clearly marked simulated-payment fallback if needed to satisfy the evaluation’s no-real-money requirement. |
| Stock race creates overselling | Revalidate stock and perform an atomic, non-negative stock update when confirming the order. |
| Admin pages expose data or actions | Apply server-side role checks and test direct URL access as a shopper. |
| Delivery rules become inconsistent across pages | Centralize delivery eligibility logic and apply it at both cart review and checkout. |
| Product deletion breaks historical orders | Deactivate products and retain item snapshots on order records. |
| Free hosting sleeps or database expires | Confirm hosting limits and keep the deployed app and database available through evaluation and demo. |

## 14. Delivery plan

1. Scaffold the ASP.NET Core MVC application and configure EF Core, Identity, and PostgreSQL.
2. Define product, plant-detail, delivery-city, cart, order, order-item, delivery, and payment models.
3. Seed products, delivery cities, and a controlled administrator account.
4. Build the catalog, search, filters, and product details.
5. Add authentication, roles, account protection, and user-owned carts.
6. Build checkout validation, order creation, and stock consistency using a simulated payment path.
7. Add order history, delivery status, and administrator management.
8. Integrate PayPal Sandbox and verify success, cancel, and failure paths.
9. Deploy early, verify the live URL in a private window, and complete the acceptance checklist.
10. Add the optional support chatbot only after the required shopper and admin flows are reliable.

## 15. Evaluation submission and demo

The course brief lists a public live URL, public GitHub repository, `CLAUDE.md`, `PLAN.md`, prompt/session logs with secrets removed, and a README containing the stack, database, extra features, and 8–10 pass/fail checks. It lists the submission cutoff as **Friday, 18 December at 8:00 PM** and a demo on **Saturday, 19 December, between 2:00 and 4:00 PM**, with a six-minute demo followed by six minutes of questions. Confirm the exact slot separately.

The demo should use the deployed live URL and show the complete shopper journey, a delivery restriction, an order and stock change, and an administrator action. Be prepared to explain the tables, key server-side actions, tests, and which parts were built with AI.

## 16. Decisions still open

- Hosting provider and database hosting plan.
- Currency and display locale.
- Exact address fields required at checkout.
- Whether orders may be cancelled by shoppers after placement.
- Whether tracking references are free text or follow a format.
- Whether the optional chatbot is included before submission.
- Exact product imagery and catalog content source.
- Whether the evaluation accepts a simulated-payment fallback if Sandbox configuration is unavailable.