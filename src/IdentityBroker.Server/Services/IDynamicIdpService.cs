using IdentityBroker.Shared.Models;

namespace IdentityBroker.Server.Services;

public interface IDynamicIdpService
{
    /// <summary>
    /// Gets all enabled IdP configurations for a tenant
    /// </summary>
    Task<List<ExternalIdpInfo>> GetTenantIdpsAsync(Guid tenantId);

    /// <summary>
    /// Dynamically registers authentication schemes for a tenant's IdPs
    /// </summary>
    Task EnsureTenantIdpsRegisteredAsync(Guid tenantId);

    /// <summary>
    /// Gets the authentication scheme name for a tenant IdP configuration
    /// </summary>
    string GetSchemeNameForIdp(Guid tenantId, Guid idpConfigId);
}
