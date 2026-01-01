using IdentityBroker.Server.Data;
using IdentityBroker.Server.Middleware;
using IdentityBroker.Server.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults (Aspire)
builder.AddServiceDefaults();

// Add memory cache for tenant resolution
builder.Services.AddMemoryCache();

// Add tenant services
builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddScoped<ITenantResolver, TenantResolver>();

// Add data protection for encrypting IdP secrets
builder.Services.AddDataProtection();

// Add dynamic IdP service
builder.Services.AddSingleton<IDynamicIdpService, DynamicIdpService>();

// Configure SQLite database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection"));

    // Use OpenIddict with EF Core
    options.UseOpenIddict();
});

// Configure OpenIddict
builder.Services.AddOpenIddict()
    .AddCore(options =>
    {
        options.UseEntityFrameworkCore()
            .UseDbContext<ApplicationDbContext>();
    })
    .AddServer(options =>
    {
        // Configure endpoints
        options.SetAuthorizationEndpointUris("/connect/authorize")
               .SetTokenEndpointUris("/connect/token");

        // Enable authorization code flow with PKCE
        options.AllowAuthorizationCodeFlow()
               .RequireProofKeyForCodeExchange();

        // Register scopes
        options.RegisterScopes("openid", "profile", "email");

        // Configure signing and encryption credentials
        options.AddDevelopmentEncryptionCertificate()
               .AddDevelopmentSigningCertificate();

        // Register ASP.NET Core host
        options.UseAspNetCore()
               .EnableAuthorizationEndpointPassthrough()
               .EnableTokenEndpointPassthrough();
    });

// Add authentication
builder.Services.AddAuthentication();

// Add authorization
builder.Services.AddAuthorization();

var app = builder.Build();

// Map default endpoints (health checks, etc.)
app.MapDefaultEndpoints();

// Initialize database
await DbInitializer.InitializeAsync(app.Services);

app.UseHttpsRedirection();

// CRITICAL: Tenant resolution must run BEFORE authentication
app.UseMiddleware<TenantResolutionMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => "Identity Broker is running!");

app.Run();
