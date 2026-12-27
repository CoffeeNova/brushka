using System.Net;
using System.Xml.Linq;
using Azure;
using Azure.Security.KeyVault.Secrets;
using Microsoft.AspNetCore.DataProtection.Repositories;

namespace Brushka.Web.Host.SessionKeys;

internal sealed class KeyVaultKeyRepository : IXmlRepository
{
    public const string SecretName = "panel-session-keys";

    private const string ContentType = "application/xml";

    private readonly SecretClient _vault;

    public KeyVaultKeyRepository(SecretClient vault)
    {
        _vault = vault;
    }

    // Key Vault refuses to read a disabled version, so it is skipped before the read.
    public IReadOnlyCollection<XElement> GetAllElements() =>
        [.. ListVersions().Where(version => version.Enabled is not false).Select(ReadKey)];

    public void StoreElement(XElement element, string friendlyName)
    {
        var secret = new KeyVaultSecret(SecretName, element.ToString(SaveOptions.DisableFormatting));
        secret.Properties.ContentType = ContentType;
        _vault.SetSecret(secret, CancellationToken.None);
    }

    // Any other failure must reach the caller: read as "no keys", it would make the framework create a new key and
    // sign every parent out.
    private List<SecretProperties> ListVersions()
    {
        try
        {
            return [.. _vault.GetPropertiesOfSecretVersions(SecretName, CancellationToken.None)];
        }
        catch (RequestFailedException exception) when (exception.Status == (int)HttpStatusCode.NotFound)
        {
            return [];
        }
    }

    private XElement ReadKey(SecretProperties version)
    {
        var secret = _vault.GetSecret(SecretName, version.Version, CancellationToken.None);
        return XElement.Parse(secret.Value.Value);
    }
}
