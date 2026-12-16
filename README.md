# LeafLine-
LeafLine is a web store for plants, pots, and gardening supplies. Shoppers can discover products, filter plants by care and suitability, place an order, and follow its delivery status. Store administrators manage the catalog, orders, delivery areas, and fulfillment status.

## Configuration (user secrets)

Secrets are not stored in the repository. Set them from the project folder (the one containing `LeafLine.csproj`) with `dotnet user-secrets`. Replace the placeholder values with your own; never commit real values.

```powershell
# Required: PostgreSQL connection string
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=leafline;Username=<db-user>;Password=<db-password>"

# Optional: creates demo@leafline.com (Shopper) at startup. Skipped when unset.
dotnet user-secrets set "Seed:DemoCustomerPassword" "<demo-password>"

# Optional, but both must be set together: creates the store admin and grants the Admin role at startup
dotnet user-secrets set "Seed:AdminEmail" "<admin-email>"
dotnet user-secrets set "Seed:AdminPassword" "<admin-password>"
```

PayPal Sandbox credentials are needed for checkout. Create a sandbox app at the PayPal Developer Dashboard and copy its client ID and secret:

```powershell
dotnet user-secrets set "PayPal:ClientId" "<sandbox-client-id>"
dotnet user-secrets set "PayPal:ClientSecret" "<sandbox-client-secret>"
```

To review or remove secrets:

```powershell
dotnet user-secrets list
dotnet user-secrets remove "Seed:DemoCustomerPassword"
```
