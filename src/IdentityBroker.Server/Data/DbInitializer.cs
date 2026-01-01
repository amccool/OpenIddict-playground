using IdentityBroker.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using System.Security.Claims;

namespace IdentityBroker.Server.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // Apply migrations
        await context.Database.EnsureCreatedAsync();

        // Seed tenants
        if (!await context.Tenants.AnyAsync())
        {
            var tenant1 = new Tenant
            {
                Id = Guid.NewGuid(),
                Name = "Acme Corporation",
                Subdomain = "tenant1",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var tenant2 = new Tenant
            {
                Id = Guid.NewGuid(),
                Name = "Contoso Ltd",
                Subdomain = "tenant2",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            context.Tenants.AddRange(tenant1, tenant2);
            await context.SaveChangesAsync();

            // Seed IdP configurations for tenant1
            context.TenantIdpConfigurations.Add(new TenantIdpConfiguration
            {
                Id = Guid.NewGuid(),
                TenantId = tenant1.Id,
                Name = "Google",
                ProviderType = "OIDC",
                Authority = "https://accounts.google.com",
                ClientId = "YOUR_GOOGLE_CLIENT_ID",
                ClientSecret = "YOUR_GOOGLE_CLIENT_SECRET",
                Scopes = "openid profile email",
                IsEnabled = true,
                DisplayOrder = 1,
                CreatedAt = DateTime.UtcNow
            });

            // Seed claim mappings for tenant1
            context.ClaimMappings.AddRange(
                new ClaimMapping
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenant1.Id,
                    ExternalClaimType = "sub",
                    InternalClaimType = ClaimTypes.NameIdentifier,
                    IsRequired = true,
                    CreatedAt = DateTime.UtcNow
                },
                new ClaimMapping
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenant1.Id,
                    ExternalClaimType = "email",
                    InternalClaimType = ClaimTypes.Email,
                    IsRequired = true,
                    CreatedAt = DateTime.UtcNow
                },
                new ClaimMapping
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenant1.Id,
                    ExternalClaimType = "name",
                    InternalClaimType = ClaimTypes.Name,
                    IsRequired = false,
                    CreatedAt = DateTime.UtcNow
                }
            );

            await context.SaveChangesAsync();
        }

        // Seed OpenIddict applications
        var applicationManager = scope.ServiceProvider
            .GetRequiredService<IOpenIddictApplicationManager>();

        if (await applicationManager.FindByClientIdAsync("tenant1_web") == null)
        {
            await applicationManager.CreateAsync(new OpenIddictApplicationDescriptor
            {
                ClientId = "tenant1_web",
                ClientSecret = "tenant1-secret",
                DisplayName = "Tenant 1 Web Application",
                RedirectUris = { new Uri("https://tenant1.myapp.local:5101/signin-oidc") },
                PostLogoutRedirectUris = { new Uri("https://tenant1.myapp.local:5101/signout-callback-oidc") },
                Permissions =
                {
                    OpenIddictConstants.Permissions.Endpoints.Authorization,
                    OpenIddictConstants.Permissions.Endpoints.Token,
                    OpenIddictConstants.Permissions.GrantTypes.AuthorizationCode,
                    OpenIddictConstants.Permissions.ResponseTypes.Code,
                    OpenIddictConstants.Permissions.Scopes.Email,
                    OpenIddictConstants.Permissions.Scopes.Profile,
                    OpenIddictConstants.Permissions.Scopes.Roles
                },
                Requirements =
                {
                    OpenIddictConstants.Requirements.Features.ProofKeyForCodeExchange
                }
            });
        }

        if (await applicationManager.FindByClientIdAsync("tenant2_web") == null)
        {
            await applicationManager.CreateAsync(new OpenIddictApplicationDescriptor
            {
                ClientId = "tenant2_web",
                ClientSecret = "tenant2-secret",
                DisplayName = "Tenant 2 Web Application",
                RedirectUris = { new Uri("https://tenant2.myapp.local:5102/signin-oidc") },
                PostLogoutRedirectUris = { new Uri("https://tenant2.myapp.local:5102/signout-callback-oidc") },
                Permissions =
                {
                    OpenIddictConstants.Permissions.Endpoints.Authorization,
                    OpenIddictConstants.Permissions.Endpoints.Token,
                    OpenIddictConstants.Permissions.GrantTypes.AuthorizationCode,
                    OpenIddictConstants.Permissions.ResponseTypes.Code,
                    OpenIddictConstants.Permissions.Scopes.Email,
                    OpenIddictConstants.Permissions.Scopes.Profile,
                    OpenIddictConstants.Permissions.Scopes.Roles
                },
                Requirements =
                {
                    OpenIddictConstants.Requirements.Features.ProofKeyForCodeExchange
                }
            });
        }
    }
}
