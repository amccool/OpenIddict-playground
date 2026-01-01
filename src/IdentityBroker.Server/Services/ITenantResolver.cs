using IdentityBroker.Shared.Models;

namespace IdentityBroker.Server.Services;

public interface ITenantResolver
{
    Task<TenantInfo?> ResolveFromSubdomainAsync(string host);
    Task<TenantInfo?> ResolveFromStateParameterAsync(string state);
}
