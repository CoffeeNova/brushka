namespace Brushka.Web.Host.Configuration;

internal sealed class SessionKeysOptions
{
    public const string SectionName = "SessionKeys";

    public string? VaultUri { get; init; }

    public string? ManagedIdentityClientId { get; init; }

    public bool UsesKeyVault => !string.IsNullOrWhiteSpace(VaultUri);
}
