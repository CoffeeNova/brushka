using System.Security.Cryptography;
using System.Xml.Linq;
using Azure;
using Azure.Core;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace Brushka.Web.Host.IntegrationTests.SessionKeys;

public sealed class UnavailableVaultTests
{
    // The host's own log collector cannot be read after a failed start.
    private FakeLogCollector _logs;

    [SetUp]
    public void CreateLogs() => _logs = FakeLogCollector.Create(new FakeLogCollectorOptions());

    [Test]
    public async Task Start_Throws_WhenVaultIsUnavailable()
    {
        // Arrange
        await using var factory = CreateFactory(UnreachableVault());

        // Act and Assert
        Should.Throw<CryptographicException>(factory.StartServer);
        _logs
            .GetSnapshot()
            .ShouldContain(record =>
                record.Level == LogLevel.Error && LogCapture.IsFrom(record, "Microsoft.AspNetCore.DataProtection")
            );
    }

    [Test]
    public async Task Start_LogsNoKeyMaterial_WhenKeyCannotBeStored()
    {
        // Arrange
        List<string> refused = [];
        await using var factory = CreateFactory(ReadOnlyVault(refused));

        // Act and Assert
        Should.Throw<CryptographicException>(factory.StartServer);
        var material = refused.SelectMany(key => XElement.Parse(key).Descendants("value")).ToList();
        material.ShouldNotBeEmpty();
        var texts = _logs.GetSnapshot().SelectMany(LogCapture.Texts).ToList();
        foreach (var value in material)
            texts.Where(text => text.Contains(value.Value, StringComparison.Ordinal)).ShouldBeEmpty();
    }

    private PanelHostFactory CreateFactory(SecretClient vault) =>
        new(configureServices: services => services.AddSingleton(_logs), vault: vault);

    private static SecretClient UnreachableVault()
    {
        var token = DelegatedTokenCredential.Create((_, _) => new AccessToken("token", DateTimeOffset.MaxValue));
        var options = new SecretClientOptions { Retry = { MaxRetries = 0 } };
        return new SecretClient(new Uri("https://127.0.0.1:1"), token, options);
    }

    private static SecretClient ReadOnlyVault(List<string> refused)
    {
        var vault = Substitute.For<SecretClient>();
        vault
            .GetPropertiesOfSecretVersions(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Pageable<SecretProperties>.FromPages([]));
        vault
            .SetSecret(Arg.Any<KeyVaultSecret>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                refused.Add(call.Arg<KeyVaultSecret>().Value);
                throw new RequestFailedException(403, "refused");
            });
        return vault;
    }
}
