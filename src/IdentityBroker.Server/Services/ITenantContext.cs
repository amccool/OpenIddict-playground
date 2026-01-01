using IdentityBroker.Shared.Models;

namespace IdentityBroker.Server.Services;

public interface ITenantContext
{
    Guid? CurrentTenantId { get; }
    TenantInfo? CurrentTenant { get; }
    void SetTenant(TenantInfo tenant);
}
