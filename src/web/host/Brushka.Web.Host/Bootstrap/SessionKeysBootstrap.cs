using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Brushka.Web.Host.Configuration;
using Brushka.Web.Host.SessionKeys;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.Extensions.Options;

namespace Brushka.Web.Host.Bootstrap;

internal static class SessionKeysBootstrap
{
    // Fixed: the default is the content root, so moving the files in the image would sign every parent out.
    private const string ApplicationName = "Brushka.Web.Host";

    private static readonly TimeSpan _vaultTimeout = TimeSpan.FromSeconds(5);

    extension(IServiceCollection services)
    {
        public void AddSessionKeys()
        {
            services.AddDataProtection().SetApplicationName(ApplicationName);
            services.AddSingleton(CreateVaultClient);
            services.AddSingleton<IXmlRepository, KeyVaultKeyRepository>();
            services
                .AddOptions<KeyManagementOptions>()
                .Configure<IOptions<SessionKeysOptions>, IServiceProvider>(UseKeyVault);
            services.AddSingleton<ISessionKeyProbe, SessionKeyProbe>();
            services.AddHostedService<SessionKeyStartup>();
        }
    }

    // The repository is resolved here and not injected, because without a vault its client cannot be created.
    private static void UseKeyVault(
        KeyManagementOptions options,
        IOptions<SessionKeysOptions> sessionKeys,
        IServiceProvider services
    )
    {
        if (sessionKeys.Value.UsesKeyVault)
            options.XmlRepository = services.GetRequiredService<IXmlRepository>();
    }

    private static SecretClient CreateVaultClient(IServiceProvider services)
    {
        var options = services.GetRequiredService<IOptions<SessionKeysOptions>>().Value;
        var identity = ManagedIdentityId.FromUserAssignedClientId(options.ManagedIdentityClientId);
        var credential = new ManagedIdentityCredential(
            new ManagedIdentityCredentialOptions(identity) { Retry = { NetworkTimeout = _vaultTimeout } }
        );
        return new SecretClient(
            new Uri(options.VaultUri!),
            credential,
            new SecretClientOptions { Retry = { NetworkTimeout = _vaultTimeout } }
        );
    }
}
