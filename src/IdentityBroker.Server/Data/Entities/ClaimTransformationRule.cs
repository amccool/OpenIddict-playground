namespace IdentityBroker.Server.Data.Entities;

public class ClaimTransformationRule
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string RuleType { get; set; } = string.Empty;
    public string? SourceClaimType { get; set; }
    public string TargetClaimType { get; set; } = string.Empty;
    public string Configuration { get; set; } = string.Empty;
    public int ExecutionOrder { get; set; }
    public bool IsEnabled { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties
    public Tenant Tenant { get; set; } = null!;
}
