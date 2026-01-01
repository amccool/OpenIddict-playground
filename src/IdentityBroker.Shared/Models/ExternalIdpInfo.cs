namespace IdentityBroker.Shared.Models;

public class ExternalIdpInfo
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ProviderType { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
}
