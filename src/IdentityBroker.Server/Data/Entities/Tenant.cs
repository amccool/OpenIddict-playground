namespace IdentityBroker.Server.Data.Entities;

public class Tenant
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Subdomain { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public ICollection<UserTenant> UserTenants { get; set; } = new List<UserTenant>();
    public ICollection<TenantIdpConfiguration> IdpConfigurations { get; set; } = new List<TenantIdpConfiguration>();
    public ICollection<ClaimMapping> ClaimMappings { get; set; } = new List<ClaimMapping>();
    public ICollection<ClaimTransformationRule> TransformationRules { get; set; } = new List<ClaimTransformationRule>();
}
