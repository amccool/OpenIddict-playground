using IdentityBroker.Server.Data;
using IdentityBroker.Shared.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;

namespace IdentityBroker.Server.Services;

public class DynamicIdpService : IDynamicIdpService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IAuthenticationSchemeProvider _schemeProvider;
    private readonly IOptionsMonitorCache<OpenIdConnectOptions> _optionsCache;
    private readonly IDataProtector _dataProtector;
    private readonly ILogger<DynamicIdpService> _logger;

    // Track registered schemes to avoid duplicate registration
    private static readonly ConcurrentDictionary<string, bool> _registeredSchemes = new();

    public DynamicIdpService(
        ApplicationDbContext dbContext,
        IAuthenticationSchemeProvider schemeProvider,
        IOptionsMonitorCache<OpenIdConnectOptions> optionsCache,
        IDataProtectionProvider dataProtectionProvider,
        ILogger<DynamicIdpService> logger)
    {
        _dbContext = dbContext;
        _schemeProvider = schemeProvider;
        _optionsCache = optionsCache;
        _dataProtector = dataProtectionProvider.CreateProtector("IdpSecrets");
        _logger = logger;
    }

    public async Task<List<ExternalIdpInfo>> GetTenantIdpsAsync(Guid tenantId)
    {
        _logger.LogDebug("Getting IdPs for tenant {TenantId}", tenantId);

        var idps = await _dbContext.TenantIdpConfigurations
            .Where(c => c.TenantId == tenantId && c.IsEnabled)
            .OrderBy(c => c.DisplayOrder)
            .Select(c => new ExternalIdpInfo
            {
                Id = c.Id,
                Name = c.Name,
                ProviderType = c.ProviderType,
                DisplayOrder = c.DisplayOrder
            })
            .ToListAsync();

        _logger.LogInformation("Found {Count} IdPs for tenant {TenantId}", idps.Count, tenantId);

        return idps;
    }

    public async Task EnsureTenantIdpsRegisteredAsync(Guid tenantId)
    {
        _logger.LogDebug("Ensuring IdP schemes are registered for tenant {TenantId}", tenantId);

        var idpConfigs = await _dbContext.TenantIdpConfigurations
            .Where(c => c.TenantId == tenantId && c.IsEnabled)
            .ToListAsync();

        foreach (var config in idpConfigs)
        {
            var schemeName = GetSchemeNameForIdp(tenantId, config.Id);

            // Check if already registered
            if (_registeredSchemes.ContainsKey(schemeName))
            {
                _logger.LogDebug("Scheme {SchemeName} already registered", schemeName);
                continue;
            }

            try
            {
                _logger.LogInformation("Registering authentication scheme {SchemeName} for IdP {IdpName}",
                    schemeName, config.Name);

                // Dynamically register OIDC authentication scheme
                var scheme = new AuthenticationScheme(
                    schemeName,
                    config.Name,
                    typeof(OpenIdConnectHandler));

                _schemeProvider.AddScheme(scheme);

                // Decrypt client secret
                string decryptedSecret;
                try
                {
                    decryptedSecret = _dataProtector.Unprotect(config.ClientSecret);
                }
                catch
                {
                    // If decryption fails, assume it's not encrypted (for development/seeding)
                    decryptedSecret = config.ClientSecret;
                    _logger.LogWarning("Failed to decrypt secret for {SchemeName}, using as-is", schemeName);
                }

                // Configure OIDC options
                var oidcOptions = new OpenIdConnectOptions
                {
                    Authority = config.Authority,
                    ClientId = config.ClientId,
                    ClientSecret = decryptedSecret,
                    ResponseType = "code",
                    SaveTokens = true,
                    GetClaimsFromUserInfoEndpoint = true,
                    UsePkce = true,

                    // Configure callback path
                    CallbackPath = $"/signin-oidc/{schemeName}",

                    // Add scopes
                    Scope = { "openid", "profile", "email" }
                };

                // Add additional scopes if specified
                if (!string.IsNullOrWhiteSpace(config.Scopes))
                {
                    var scopes = config.Scopes.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    foreach (var scope in scopes)
                    {
                        if (!oidcOptions.Scope.Contains(scope))
                        {
                            oidcOptions.Scope.Add(scope);
                        }
                    }
                }

                // Configure events for claims transformation
                oidcOptions.Events = new OpenIdConnectEvents
                {
                    OnTokenValidated = async context =>
                    {
                        _logger.LogDebug("Token validated for scheme {SchemeName}", schemeName);
                        // Claims transformation will be handled in Phase 6
                        await Task.CompletedTask;
                    },
                    OnRemoteFailure = context =>
                    {
                        _logger.LogError(context.Failure,
                            "Remote authentication failure for scheme {SchemeName}", schemeName);
                        return Task.CompletedTask;
                    }
                };

                // Cache the options
                _optionsCache.TryAdd(schemeName, oidcOptions);

                // Mark as registered
                _registeredSchemes.TryAdd(schemeName, true);

                _logger.LogInformation("Successfully registered scheme {SchemeName}", schemeName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to register scheme {SchemeName} for IdP {IdpName}",
                    schemeName, config.Name);
                throw;
            }
        }
    }

    public string GetSchemeNameForIdp(Guid tenantId, Guid idpConfigId)
    {
        return $"tenant_{tenantId:N}_idp_{idpConfigId:N}";
    }
}
