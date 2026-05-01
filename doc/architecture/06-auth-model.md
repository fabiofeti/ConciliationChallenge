# 06 — Authentication & Authorisation Model

No external identity provider. JWT Bearer tokens are issued with a static signing key and carry permission claims directly.

```mermaid
flowchart LR
    TokenSource["JWT Token<br>(issued externally or via<br>/auth/token demo endpoint)"]
    JWT["JWT Payload<br>─────────────<br>sub: user-guid<br>permission: transactions:read<br>permission: transactions:write<br>permission: consolidation:read"]
    Middleware["ASP.NET Core<br>JWT Bearer Middleware<br>(validates signature + issuer)"]
    ClaimsTransform["SimpleClaimsTransformation<br>(reads permission claims<br>from ClaimsPrincipal — no DB call)"]
    PolicyProvider["PermissionAuthorizationPolicyProvider<br>(creates policy on-demand<br>for any permission string)"]
    Handler["PermissionAuthorizationHandler<br>(checks if ClaimsPrincipal<br>has the required permission claim)"]
    Endpoint["IEndpoint<br>.RequireAuthorization<br>('transactions:write')"]

    TokenSource -->|"Bearer token<br>in Authorization header"| Middleware
    Middleware --> ClaimsTransform
    ClaimsTransform --> PolicyProvider
    PolicyProvider --> Handler
    Endpoint -->|"declares required<br>permission"| PolicyProvider
```

## Key Difference from evently

evently uses Keycloak — `CustomClaimsTransformation` queries the Users DB to resolve permissions.

CashFlow uses `SimpleClaimsTransformation` — reads `permission` claims already present in the JWT payload. No DB call, no external IdP round-trip.

## Permission Constants

```csharp
// Transactions/Presentation/Permissions.cs
internal static class Permissions
{
    internal const string Read  = "transactions:read";
    internal const string Write = "transactions:write";
}

// Consolidation/Presentation/Permissions.cs
internal static class Permissions
{
    internal const string Read = "consolidation:read";
}
```

## JWT appsettings

```json
"Authentication": {
  "Audience": "cashflow-api",
  "TokenValidationParameters": {
    "ValidIssuers": ["cashflow-api"],
    "IssuerSigningKey": "your-super-secret-key-32-chars-minimum"
  },
  "RequireHttpsMetadata": false
}
```

## Endpoint Declaration

```csharp
app.MapPost("transactions", async (...) => { ... })
   .RequireAuthorization(Permissions.Write)
   .WithTags(Tags.Transactions);
```

Policies are created dynamically from the permission string at startup — no manual `AddPolicy` calls needed.
