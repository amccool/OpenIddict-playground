# Configuring External Identity Providers for Tenants

This guide explains how to add and configure external OIDC identity providers for tenants in the Identity Broker.

## Overview

The Identity Broker supports dynamic, per-tenant configuration of external OIDC identity providers. Each tenant can have multiple IdPs configured (Google, Azure AD, Okta, Auth0, etc.), and users will see a list of available IdPs when they attempt to log in.

## Architecture

- **TenantIdpConfiguration**: Database entity storing IdP configuration per tenant
- **DynamicIdpService**: Service that dynamically registers OIDC authentication schemes at runtime
- **Authentication Schemes**: Each tenant-IdP combination gets a unique scheme name: `tenant_{tenantId}_idp_{idpConfigId}`
- **Encryption**: Client secrets are encrypted using ASP.NET Data Protection

## Adding an IdP for a Tenant

### Method 1: Direct Database Insert (For Development/Testing)

You can add an IdP configuration directly to the database:

```sql
INSERT INTO TenantIdpConfigurations (
    Id, TenantId, Name, ProviderType, Authority,
    ClientId, ClientSecret, Scopes, IsEnabled, DisplayOrder, CreatedAt
) VALUES (
    'new-guid-here',
    'tenant-guid-here',
    'Google Workspace',
    'OIDC',
    'https://accounts.google.com',
    'your-client-id.apps.googleusercontent.com',
    'your-client-secret',
    'openid profile email',
    1,
    1,
    datetime('now')
);
```

### Method 2: Programmatically via DbContext

```csharp
var idpConfig = new TenantIdpConfiguration
{
    Id = Guid.NewGuid(),
    TenantId = tenantId,
    Name = "Google Workspace",
    ProviderType = "OIDC",
    Authority = "https://accounts.google.com",
    ClientId = "your-client-id.apps.googleusercontent.com",
    ClientSecret = "your-client-secret",
    Scopes = "openid profile email",
    IsEnabled = true,
    DisplayOrder = 1,
    CreatedAt = DateTime.UtcNow
};

await dbContext.TenantIdpConfigurations.AddAsync(idpConfig);
await dbContext.SaveChangesAsync();
```

### Method 3: Via Admin API (To be implemented in Phase 11)

In the future, you'll create an admin API endpoint:

```http
POST /api/admin/tenants/{tenantId}/idps
Content-Type: application/json

{
  "name": "Google Workspace",
  "providerType": "OIDC",
  "authority": "https://accounts.google.com",
  "clientId": "your-client-id.apps.googleusercontent.com",
  "clientSecret": "your-client-secret",
  "scopes": "openid profile email",
  "isEnabled": true,
  "displayOrder": 1
}
```

## Configuring Popular Identity Providers

### Google Workspace / Google Cloud

1. **Create OAuth 2.0 Credentials:**
   - Go to [Google Cloud Console](https://console.cloud.google.com/)
   - Navigate to: APIs & Services → Credentials
   - Click "Create Credentials" → "OAuth 2.0 Client ID"
   - Application type: "Web application"
   - Name: "Identity Broker - Tenant1"

2. **Configure Redirect URIs:**
   ```
   https://broker.myapp.local:5001/signin-oidc/tenant_{tenantId}_idp_{idpConfigId}
   ```

   Example:
   ```
   https://broker.myapp.local:5001/signin-oidc/tenant_abc123_idp_def456
   ```

3. **Get Client ID and Secret:**
   - Copy the Client ID (e.g., `123456789.apps.googleusercontent.com`)
   - Copy the Client Secret

4. **Add to Database:**
   ```csharp
   new TenantIdpConfiguration
   {
       Name = "Google",
       ProviderType = "OIDC",
       Authority = "https://accounts.google.com",
       ClientId = "123456789.apps.googleusercontent.com",
       ClientSecret = "GOCSPX-xxxxxxxxxxxxx",
       Scopes = "openid profile email",
       IsEnabled = true,
       DisplayOrder = 1
   }
   ```

### Azure Active Directory (Microsoft Entra ID)

1. **Register Application:**
   - Go to [Azure Portal](https://portal.azure.com/)
   - Navigate to: Azure Active Directory → App registrations
   - Click "New registration"
   - Name: "Identity Broker - Tenant1"
   - Supported account types: Choose based on your needs
   - Redirect URI: `https://broker.myapp.local:5001/signin-oidc/tenant_xxx_idp_yyy`

2. **Configure Application:**
   - Certificates & secrets → New client secret
   - Copy the secret value (only shown once!)
   - API permissions → Add "openid", "profile", "email"

3. **Get Configuration:**
   - Overview → Copy "Application (client) ID"
   - Overview → Copy "Directory (tenant) ID"
   - Authority: `https://login.microsoftonline.com/{tenantId}/v2.0`

4. **Add to Database:**
   ```csharp
   new TenantIdpConfiguration
   {
       Name = "Azure AD",
       ProviderType = "OIDC",
       Authority = "https://login.microsoftonline.com/your-tenant-id/v2.0",
       ClientId = "your-application-client-id",
       ClientSecret = "your-client-secret",
       Scopes = "openid profile email",
       IsEnabled = true,
       DisplayOrder = 2
   }
   ```

### Okta

1. **Create Application:**
   - Go to Okta Admin Console
   - Applications → Create App Integration
   - Sign-in method: "OIDC - OpenID Connect"
   - Application type: "Web Application"

2. **Configure:**
   - Sign-in redirect URIs: `https://broker.myapp.local:5001/signin-oidc/tenant_xxx_idp_yyy`
   - Sign-out redirect URIs: `https://broker.myapp.local:5001/signout-callback-oidc`
   - Assignments: Choose which users can access

3. **Get Configuration:**
   - Copy Client ID
   - Copy Client Secret
   - Authority: `https://your-domain.okta.com` (or `https://your-domain.oktapreview.com`)

4. **Add to Database:**
   ```csharp
   new TenantIdpConfiguration
   {
       Name = "Okta",
       ProviderType = "OIDC",
       Authority = "https://dev-12345.okta.com",
       ClientId = "0oa1abc2def3ghi4jkl5",
       ClientSecret = "your-secret-here",
       Scopes = "openid profile email",
       IsEnabled = true,
       DisplayOrder = 3
   }
   ```

### Auth0

1. **Create Application:**
   - Go to Auth0 Dashboard
   - Applications → Create Application
   - Choose "Regular Web Applications"
   - Name: "Identity Broker - Tenant1"

2. **Configure:**
   - Allowed Callback URLs: `https://broker.myapp.local:5001/signin-oidc/tenant_xxx_idp_yyy`
   - Allowed Logout URLs: `https://broker.myapp.local:5001/signout-callback-oidc`

3. **Get Configuration:**
   - Copy Client ID
   - Copy Client Secret
   - Authority: `https://your-domain.auth0.com` (from Domain field)

4. **Add to Database:**
   ```csharp
   new TenantIdpConfiguration
   {
       Name = "Auth0",
       ProviderType = "OIDC",
       Authority = "https://dev-xyz123.us.auth0.com",
       ClientId = "your-client-id",
       ClientSecret = "your-client-secret",
       Scopes = "openid profile email",
       IsEnabled = true,
       DisplayOrder = 4
   }
   ```

## Configuration Properties

### TenantIdpConfiguration Properties

| Property | Type | Required | Description |
|----------|------|----------|-------------|
| `Id` | Guid | Yes | Unique identifier for this IdP configuration |
| `TenantId` | Guid | Yes | The tenant this IdP belongs to |
| `Name` | string | Yes | Display name shown to users (e.g., "Google Workspace") |
| `ProviderType` | string | Yes | Always "OIDC" for now (SAML support planned for future) |
| `Authority` | string | Yes | OIDC discovery endpoint (e.g., "https://accounts.google.com") |
| `ClientId` | string | Yes | OAuth 2.0 Client ID from the IdP |
| `ClientSecret` | string | Yes | OAuth 2.0 Client Secret (will be encrypted) |
| `Scopes` | string | No | Space-separated scopes (default: "openid profile email") |
| `IsEnabled` | bool | Yes | Set to false to temporarily disable without deleting |
| `DisplayOrder` | int | Yes | Order in which IdPs appear on login page (1 = first) |
| `CreatedAt` | DateTime | Yes | Timestamp when configuration was created |

## How Authentication Scheme Registration Works

The `DynamicIdpService` handles dynamic registration:

1. **On First Request**: When a user attempts to authenticate
2. **Lookup**: Service queries `TenantIdpConfigurations` for enabled IdPs
3. **Generate Scheme Name**: Creates unique name: `tenant_{tenantId}_idp_{idpConfigId}`
4. **Check Cache**: If already registered, skip
5. **Register Scheme**: Calls `IAuthenticationSchemeProvider.AddScheme()`
6. **Configure Options**: Sets up `OpenIdConnectOptions` with Authority, ClientId, etc.
7. **Decrypt Secret**: Uses `IDataProtector` to decrypt client secret
8. **Cache Options**: Stores in `IOptionsMonitorCache<OpenIdConnectOptions>`
9. **Mark Registered**: Adds to `ConcurrentDictionary` to prevent duplicate registration

## Security Best Practices

### Client Secret Encryption

Client secrets should be encrypted before storing in the database:

```csharp
// When adding new IdP configuration
var dataProtector = dataProtectionProvider.CreateProtector("IdpSecrets");
config.ClientSecret = dataProtector.Protect(plainTextSecret);
```

The `DynamicIdpService` automatically decrypts secrets when registering schemes.

### Redirect URI Validation

The IdP **must** be configured with the exact redirect URI:

```
https://broker.myapp.local:5001/signin-oidc/tenant_{tenantId}_idp_{idpConfigId}
```

**Important**: The tenant ID and IdP config ID must match exactly. The scheme name is deterministic based on these GUIDs.

### HTTPS Only

**Never** configure IdPs with HTTP redirect URIs in production. All authentication flows must use HTTPS.

## Testing IdP Configuration

### 1. Verify IdP is Registered

Check the database:

```sql
SELECT Id, TenantId, Name, Authority, IsEnabled, DisplayOrder
FROM TenantIdpConfigurations
WHERE TenantId = 'your-tenant-id'
ORDER BY DisplayOrder;
```

### 2. Test Authentication Flow

1. Visit tenant website: `https://tenant1.myapp.local:5101`
2. Click "Login"
3. Should redirect to broker: `https://broker.myapp.local:5001/connect/authorize`
4. Should see IdP selection page with your configured IdP(s)
5. Click IdP button
6. Should redirect to external IdP
7. After authentication, should return to broker
8. Should redirect back to tenant website as authenticated user

### 3. Check Logs

The `DynamicIdpService` logs detailed information:

```
[Information] Registering authentication scheme tenant_abc_idp_def for IdP Google
[Information] Successfully registered scheme tenant_abc_idp_def
```

If there are issues, check for errors:

```
[Error] Failed to register scheme tenant_abc_idp_def for IdP Google
```

## Troubleshooting

### "Invalid redirect URI" error

**Problem**: The redirect URI configured in the IdP doesn't match the one the broker is using.

**Solution**:
1. Get the actual scheme name from logs
2. Update IdP configuration with: `https://broker.myapp.local:5001/signin-oidc/{schemeName}`

### "No tenant found" error

**Problem**: Tenant resolution is failing.

**Solution**:
1. Verify tenant exists in database with correct subdomain
2. Check hosts file has entry for subdomain
3. Ensure `TenantResolutionMiddleware` is registered before authentication

### "IdP not showing up on login page"

**Problem**: IdP configuration is not being loaded.

**Solution**:
1. Verify `IsEnabled = true` in database
2. Check `TenantId` matches the tenant you're testing with
3. Clear any caches
4. Restart the application

### "Client secret decryption failed"

**Problem**: Secrets encrypted with one key can't be decrypted with another.

**Solution**:
1. For development, don't encrypt secrets (or use consistent keys)
2. For production, ensure Data Protection keys are persisted and shared across instances
3. Re-encrypt secrets with current key

## Advanced Configuration

### Multiple Tenants, Same IdP

You can configure the same IdP (e.g., Google) for multiple tenants, each with different OAuth apps:

```sql
-- Tenant 1 - Google
INSERT INTO TenantIdpConfigurations (...)
VALUES (..., 'tenant1-guid', 'Google', ..., 'client-id-1', 'secret-1', ...);

-- Tenant 2 - Google (different OAuth app)
INSERT INTO TenantIdpConfigurations (...)
VALUES (..., 'tenant2-guid', 'Google', ..., 'client-id-2', 'secret-2', ...);
```

Each gets a unique scheme name based on tenant and IdP configuration IDs.

### Custom Scopes

Add additional scopes beyond the defaults:

```csharp
Scopes = "openid profile email groups roles custom_scope"
```

These will be requested from the external IdP during authentication.

### Disabling an IdP Temporarily

Instead of deleting, set `IsEnabled = false`:

```sql
UPDATE TenantIdpConfigurations
SET IsEnabled = 0
WHERE Id = 'idp-config-guid';
```

The IdP will no longer appear on the login page, but configuration is preserved.

## Next Steps

After configuring IdPs:

1. **Test the flow** with real external IdP credentials
2. **Configure claim mappings** (Phase 6) to map external claims to internal claims
3. **Add transformation rules** (Phase 6) for custom claim logic
4. **Build Admin UI** (Phase 11) for managing IdPs without direct database access

## Related Documentation

- [CLAUDE.md](./CLAUDE.md) - Overall project documentation
- [Implementation Plan](C:\Users\AlexMcCool\.claude\plans\typed-percolating-hopcroft.md) - Detailed implementation steps
- [Multi-Tenant Architecture](./CLAUDE.md#multi-tenancy) - How multi-tenancy works
