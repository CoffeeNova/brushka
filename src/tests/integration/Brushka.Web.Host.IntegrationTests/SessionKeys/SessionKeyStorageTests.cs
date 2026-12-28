using System.Net;
using Azure.Security.KeyVault.Secrets;
using Brushka.Web.Host.IntegrationTests.Sessions;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Web.Host.IntegrationTests.SessionKeys;

public sealed class SessionKeyStorageTests
{
    private const string SecretName = "panel-session-keys";
    private const string ContentType = "application/xml";

    private KeyVaultEmulator _vault;

    [SetUp]
    public async Task StartVault() => _vault = await KeyVaultEmulator.Start();

    [TearDown]
    public async Task StopVault() => await _vault.DisposeAsync();

    [Test]
    public async Task Start_StoresKey_WhenVaultIsEmpty()
    {
        // Act
        await using var host = await PanelTestHost.Start(vault: _vault.Client);

        // Assert
        var versions = await Versions(_vault.Client);
        versions.ShouldHaveSingleItem().ContentType.ShouldBe(ContentType);
    }

    [Test]
    public async Task GetUser_KeepsSession_WhenHostRestarts()
    {
        // Arrange
        var cookies = await SignInAndStop();
        await using var restarted = await PanelTestHost.Start(vault: _vault.Client);

        // Act and Assert
        await restarted.NewBrowser(cookies).AssertSignedIn();
        var versions = await Versions(_vault.Client);
        versions.ShouldHaveSingleItem();
    }

    [Test]
    public async Task GetUser_KeepsSession_WhenKeyWasRotated()
    {
        // Arrange
        var cookies = await SignInAndStop(RotateKey);
        await using var restarted = await PanelTestHost.Start(vault: _vault.Client);

        // Act and Assert
        await restarted.NewBrowser(cookies).AssertSignedIn();
    }

    [Test]
    public async Task SignIn_UsesNewKey_WhenKeyWasRotated()
    {
        // Arrange
        var newKey = Guid.Empty;
        await SignInAndStop(host => newKey = RotateKey(host));
        await using var restarted = await PanelTestHost.Start(vault: _vault.Client);

        // Act
        var browser = await restarted.SignedInBrowser();

        // Assert
        SessionTickets.KeyId(browser).ShouldBe(newKey);
    }

    [Test]
    public async Task GetUser_EndsSession_WhenVaultHasNoKeys()
    {
        // Arrange
        var cookies = await SignInAndStop();
        await using var emptyVault = await KeyVaultEmulator.Start();
        await using var restarted = await PanelTestHost.Start(vault: emptyVault.Client);

        // Act
        using var response = await restarted.NewBrowser(cookies).Get("/auth/user");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        var versions = await Versions(emptyVault.Client);
        versions.ShouldHaveSingleItem();
    }

    [Test]
    public async Task SignIn_LogsNoKeyMaterial_WhenKeysAreInVault()
    {
        // Arrange
        await using var host = await PanelTestHost.Start(vault: _vault.Client);

        // Act
        var browser = await host.SignedInBrowser();

        // Assert
        LogCapture.AssertContainsNone(host.Logs(), await StoredKeyMaterial());
        host.AssertLogsArePrivate(browser);
    }

    [Test]
    public async Task Start_LogsNoKeyMaterial_WhenStoredKeyIsBroken()
    {
        // Arrange
        const string Material = "YnJva2VuLWtleS1tYXRlcmlhbA==";
        var broken = $"""<key id="{Guid.NewGuid()}" version="1"><value>{Material}</value></key>""";
        await _vault.Client.SetSecretAsync(SecretName, broken);

        // Act
        await using var host = await PanelTestHost.Start(vault: _vault.Client);

        // Assert
        LogCapture.AssertContainsNone(host.Logs(), [Material]);
    }

    private static Guid RotateKey(PanelTestHost host)
    {
        var now = DateTimeOffset.UtcNow;
        var keys = host.Factory.Services.GetRequiredService<IKeyManager>();
        return keys.CreateNewKey(now, now.AddDays(90)).KeyId;
    }

    private async Task<IReadOnlyDictionary<string, string>> SignInAndStop(Func<PanelTestHost, Guid>? beforeStop = null)
    {
        await using var host = await PanelTestHost.Start(vault: _vault.Client);
        var browser = await host.SignedInBrowser();
        beforeStop?.Invoke(host);
        return browser.Cookies;
    }

    private static ValueTask<List<SecretProperties>> Versions(SecretClient vault) =>
        vault.GetPropertiesOfSecretVersionsAsync(SecretName).ToListAsync();

    private async Task<List<string>> StoredKeyMaterial()
    {
        List<string> material = [];
        foreach (var version in await Versions(_vault.Client))
        {
            var secret = await _vault.Client.GetSecretAsync(SecretName, version.Version, CancellationToken.None);
            material.AddRange(KeyXml.SecretValues(secret.Value.Value));
        }

        return material;
    }
}
