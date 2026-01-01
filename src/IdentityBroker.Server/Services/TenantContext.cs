using IdentityBroker.Shared.Models;

namespace IdentityBroker.Server.Services;

public class TenantContext : ITenantContext
{
    private static readonly AsyncLocal<TenantInfo?> _currentTenant = new();

    public Guid? CurrentTenantId => _currentTenant.Value?.Id;

    public TenantInfo? CurrentTenant => _currentTenant.Value;

    public void SetTenant(TenantInfo tenant)
    {
        _currentTenant.Value = tenant;
    }
}
