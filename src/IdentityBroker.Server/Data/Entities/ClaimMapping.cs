namespace IdentityBroker.Server.Data.Entities;

public class ClaimMapping
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string ExternalClaimType { get; set; } = string.Empty;
    public string InternalClaimType { get; set; } = string.Empty;
    public bool IsRequired { get; set; }
    public string? DefaultValue { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties
    public Tenant Tenant { get; set; } = null!;
}
