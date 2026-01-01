# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

This is a multi-tenant identity broker POC built with .NET Aspire and OpenIddict. The broker acts as an OIDC provider that federates authentication to external IdPs (Google, Azure AD, Okta, etc.), transforms claims per tenant configuration, and issues tenant-scoped tokens.

## Architecture

### Components

- **IdentityBroker.Server** - OpenIddict-based identity broker that federates to external OIDC providers
- **IdentityBroker.Web** - Multi-tenant client web application
- **IdentityBroker.AppHost** - .NET Aspire orchestration
- **IdentityBroker.ServiceDefaults** - Shared Aspire service configuration
- **IdentityBroker.Shared** - Shared models and constants

### Authentication Flow

1. User visits tenant-specific URL (e.g., `tenant1.myapp.local:5101`)
2. Clicks login → redirects to Identity Broker (`broker.myapp.local:5001`)
3. Broker shows list of configured IdPs for that tenant (as buttons)
4. User selects IdP → redirects to external IdP (Google, Azure AD, etc.)
5. External IdP authenticates user → returns to broker with external claims
6. Broker transforms claims per tenant configuration (mappings + custom rules)
7. Broker issues OUR OIDC tokens (tenant-scoped with `tenant_id` claim)
8. User returns to tenant website as authenticated user

### Multi-Tenancy

- **Tenant Identification**: Via subdomain (e.g., tenant1.myapp.local, tenant2.myapp.local)
- **Data Isolation**: SQLite database with TenantId discriminator column + EF Core global query filters
- **Users**: Can belong to multiple tenants (UserTenants many-to-many table)
- **Token Scope**: Tokens are single-tenant scoped (must re-authenticate for different tenants)

### Database Schema

- **Tenants** - Tenant configuration (Id, Name, Subdomain, IsActive)
- **Users** - User accounts (Id, Email, FirstName, LastName)
- **UserTenants** - Many-to-many relationship (UserId, TenantId, ExternalUserId, ExternalIdpName)
- **TenantIdpConfiguration** - External IdP configuration per tenant (Authority, ClientId, ClientSecret, Scopes)
- **ClaimMapping** - Tenant-specific claim mappings (ExternalClaimType → InternalClaimType)
- **ClaimTransformationRule** - Custom transformation rules (Regex, Static, Concatenate, Lookup)
- **OpenIddict entities** - Applications, Authorizations, Scopes, Tokens

## Current Progress

### Completed (Phases 1-5)

✅ Solution structure created with all projects
✅ Aspire AppHost configured with database connection string
✅ Project references set up (Server/Web → ServiceDefaults, Shared)
✅ OpenIddict packages added to Server project
✅ Database entities created:
  - Tenant, User, UserTenant (many-to-many)
  - TenantIdpConfiguration (external IdP configs per tenant)
  - ClaimMapping (claim transformations per tenant)
  - ClaimTransformationRule (custom transformation rules)
✅ ApplicationDbContext created with:
  - DbSets for all entities + OpenIddict entities
  - Composite key for UserTenant
  - Indexes (Tenant.Subdomain unique, User.Email unique)
  - Relationships configured
  - OpenIddict integration
✅ DbInitializer created to seed test data
✅ Server Program.cs configured with OpenIddict
✅ EF Core migration created
✅ Tenant resolution system implemented:
  - TenantInfo and ExternalIdpInfo models
  - ITenantContext/TenantContext (AsyncLocal for thread-safe storage)
  - ITenantResolver/TenantResolver (subdomain + state parameter resolution with caching)
  - TenantResolutionMiddleware (runs before authentication)
  - Global query filters in ApplicationDbContext
  - Services registered in Program.cs
✅ Dynamic External IdP Registration implemented:
  - IDynamicIdpService and DynamicIdpService
  - GetTenantIdpsAsync() - queries enabled IdPs for tenant
  - EnsureTenantIdpsRegisteredAsync() - dynamically registers OIDC schemes at runtime
  - GetSchemeNameForIdp() - generates unique scheme names (tenant_{tenantId}_idp_{idpConfigId})
  - Uses IAuthenticationSchemeProvider for runtime scheme registration
  - Configures OpenIdConnectOptions with Authority, ClientId, ClientSecret
  - Tracks registered schemes with ConcurrentDictionary to avoid duplicates
  - Decrypts ClientSecret using IDataProtector
  - Data protection configured in Program.cs
  - Service registered as singleton
  - Comprehensive documentation created: CONFIGURING_IDPS.md

### Next Steps (Phase 6)

**Phase 6 - Claims Transformation Engine:**
- Create rule configuration models (RegexRuleConfig, StaticRuleConfig, ConcatenateRuleConfig, LookupRuleConfig)
- Create IClaimsTransformationService and ClaimsTransformationService:
  - TransformClaimsAsync() - transforms external claims to internal claims
  - Load and apply ClaimMappings (external claim type → internal claim type)
  - Handle required claims with default values
  - Load and apply ClaimTransformationRules (ordered by ExecutionOrder)
  - Support multiple rule types: Regex, Static, Concatenate, Lookup
  - Cache mappings and rules per tenant
- Register service in Program.cs

## Build Commands

### Run the solution
```bash
cd src/IdentityBroker.AppHost
dotnet run
```

### Build specific project
```bash
dotnet build src/IdentityBroker.Server/IdentityBroker.Server.csproj
```

### Restore packages
```bash
dotnet restore
```

### Run EF Core migrations
```bash
cd src/IdentityBroker.Server
dotnet ef database update
```

## Local Development Setup

### Hosts File Configuration (Required)

Edit `C:\Windows\System32\drivers\etc\hosts` (requires Administrator):
```
127.0.0.1 broker.myapp.local
127.0.0.1 tenant1.myapp.local
127.0.0.1 tenant2.myapp.local
```

Flush DNS cache:
```powershell
ipconfig /flushdns
```

### Development Certificate (To be done)

Generate development certificate:
```bash
dotnet dev-certs https -ep aspnetapp.pfx -p password --trust
```

## Critical Implementation Notes

### OpenIddict Federation Pattern
- OpenIddict acts as BOTH server (issuing tokens) AND client (federating to external IdPs)
- Use passthrough endpoints for custom authorization logic
- Set claim destinations properly for claims to appear in tokens (AccessToken vs IdentityToken)

### Dynamic Authentication Schemes
- Authentication schemes must be registered at runtime based on tenant IdP configuration
- Use `IAuthenticationSchemeProvider.AddScheme()` to dynamically register OIDC schemes
- Scheme name format: `tenant_{tenantId}_idp_{idpConfigId}`
- Track registered schemes to avoid duplicates

### Tenant Context Management
- Use `AsyncLocal<TenantInfo>` for thread-safe tenant storage
- Tenant resolution middleware MUST run BEFORE authentication middleware
- OAuth state parameter carries tenant context through external IdP redirects
- Tenant context is needed for EF Core global query filters

### Claims Transformation
- External claims → ClaimMapping → ClaimTransformationRules → Internal claims → Token claims
- Order matters: apply mappings first, then transformation rules
- Rule configurations stored as JSON for flexibility
- Cache mappings and rules per tenant for performance

### Security
- Encrypt IdP client secrets using ASP.NET Data Protection
- Validate `tenant_id` claim on all protected resources
- Use PKCE for authorization code flow (RequireProofKeyForCodeExchange)
- Global query filters enforce tenant isolation at database level

## Project Structure

```
OpenIddict-Playground/
├── src/
│   ├── IdentityBroker.AppHost/         # Aspire orchestration
│   │   └── AppHost.cs                   # Configures SQLite, Server, and Web projects
│   ├── IdentityBroker.ServiceDefaults/ # Shared Aspire config (OpenTelemetry, resilience)
│   ├── IdentityBroker.Shared/          # Shared models (TenantInfo, ExternalIdpInfo)
│   ├── IdentityBroker.Server/          # OpenIddict Identity Broker
│   │   ├── Data/                        # Database entities and DbContext
│   │   ├── Services/                    # Core services (TenantResolver, DynamicIdpService, ClaimsTransformation)
│   │   ├── Middleware/                  # TenantResolutionMiddleware
│   │   ├── Controllers/                 # Authorization, Authentication, Userinfo controllers
│   │   └── Program.cs                   # OpenIddict configuration
│   └── IdentityBroker.Web/             # Tenant-aware client application
│       ├── Controllers/                 # Home, Account controllers
│       └── Program.cs                   # OIDC client configuration
└── OpenIddict-Playground.sln

```

## Testing URLs (After Setup)

- Aspire Dashboard: `https://localhost:15001` (or port shown in console)
- Identity Broker: `https://broker.myapp.local:5001`
- Tenant 1 Web: `https://tenant1.myapp.local:5101`
- Tenant 2 Web: `https://tenant2.myapp.local:5102`

## External IdP Configuration (To be done later)

To test with real external IdPs:

**Google:**
1. Go to Google Cloud Console
2. Create OAuth 2.0 credentials
3. Authorized redirect URIs: `https://broker.myapp.local:5001/signin-oidc/{schemeName}`
4. Update DbInitializer with real ClientId and ClientSecret

## Future Enhancements (Post-POC)

- Admin UI for managing tenants, IdPs, claim mappings, transformation rules
- Production database (SQL Server/PostgreSQL instead of SQLite)
- Production certificates
- Distributed cache (Redis)
- SAML 2.0 support
- Cross-tenant SSO
- Audit logging
- Rate limiting

## Implementation Plan Reference

The full implementation plan is located at:
`C:\Users\AlexMcCool\.claude\plans\typed-percolating-hopcroft.md`

Refer to this for detailed step-by-step implementation guidance.
