using IdentityBroker.Server.Data;
using IdentityBroker.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace IdentityBroker.Server.Services;

public class TenantResolver : ITenantResolver
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IMemoryCache _cache;
    private readonly ILogger<TenantResolver> _logger;

    public TenantResolver(
        ApplicationDbContext dbContext,
        IMemoryCache cache,
        ILogger<TenantResolver> logger)
    {
        _dbContext = dbContext;
        _cache = cache;
        _logger = logger;
    }

    public async Task<TenantInfo?> ResolveFromSubdomainAsync(string host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return null;
        }

        // Parse subdomain from host
        // Example: "tenant1.myapp.local" -> "tenant1"
        // Also handle "localhost" for local development
        var parts = host.Split('.');

        string subdomain;
        if (parts.Length == 1)
        {
            // localhost or single hostname - no subdomain
            return null;
        }
        else
        {
            subdomain = parts[0];
        }

        // Special case: skip "broker" subdomain (that's the identity broker itself)
        if (subdomain.Equals("broker", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        _logger.LogDebug("Resolving tenant from subdomain: {Subdomain}", subdomain);

        // Check cache first
        var cacheKey = $"tenant_subdomain_{subdomain.ToLowerInvariant()}";
        if (_cache.TryGetValue<TenantInfo>(cacheKey, out var cached) && cached != null)
        {
            _logger.LogDebug("Found tenant in cache: {TenantId}", cached.Id);
            return cached;
        }

        // Query database
        var tenant = await _dbContext.Tenants
            .Where(t => t.Subdomain == subdomain && t.IsActive)
            .Select(t => new TenantInfo
            {
                Id = t.Id,
                Name = t.Name,
                Subdomain = t.Subdomain
            })
            .FirstOrDefaultAsync();

        if (tenant != null)
        {
            _logger.LogInformation("Resolved tenant {TenantId} from subdomain {Subdomain}", tenant.Id, subdomain);
            _cache.Set(cacheKey, tenant, TimeSpan.FromMinutes(15));
        }
        else
        {
            _logger.LogWarning("No tenant found for subdomain: {Subdomain}", subdomain);
        }

        return tenant;
    }

    public async Task<TenantInfo?> ResolveFromStateParameterAsync(string state)
    {
        if (string.IsNullOrWhiteSpace(state))
        {
            return null;
        }

        // OAuth state parameter format: "tenantId:randomNonce"
        var parts = state.Split(':', 2);
        if (parts.Length != 2)
        {
            _logger.LogWarning("Invalid state parameter format: {State}", state);
            return null;
        }

        if (!Guid.TryParse(parts[0], out var tenantId))
        {
            _logger.LogWarning("Invalid tenant ID in state parameter: {State}", state);
            return null;
        }

        _logger.LogDebug("Resolving tenant from state parameter: {TenantId}", tenantId);

        // Check cache
        var cacheKey = $"tenant_id_{tenantId}";
        if (_cache.TryGetValue<TenantInfo>(cacheKey, out var cached) && cached != null)
        {
            _logger.LogDebug("Found tenant in cache: {TenantId}", cached.Id);
            return cached;
        }

        // Query database
        var tenant = await _dbContext.Tenants
            .Where(t => t.Id == tenantId && t.IsActive)
            .Select(t => new TenantInfo
            {
                Id = t.Id,
                Name = t.Name,
                Subdomain = t.Subdomain
            })
            .FirstOrDefaultAsync();

        if (tenant != null)
        {
            _logger.LogInformation("Resolved tenant {TenantId} from state parameter", tenant.Id);
            _cache.Set(cacheKey, tenant, TimeSpan.FromMinutes(15));
        }
        else
        {
            _logger.LogWarning("No tenant found for ID: {TenantId}", tenantId);
        }

        return tenant;
    }
}
