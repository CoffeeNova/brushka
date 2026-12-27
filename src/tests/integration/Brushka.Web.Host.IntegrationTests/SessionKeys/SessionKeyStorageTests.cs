using System.Net;
using System.Xml.Linq;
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
        Versions().ShouldHaveSingleItem().ContentType.ShouldBe(ContentType);
    }

    [Test]
    public async Task GetUser_KeepsSession_WhenHostRestarts()
    {
        // Arrange
        var cookies = await SignInAndStop();
        await using var restarted = await PanelTestHost.Start(vault: _vault.Client);

        // Act
        await restarted.NewBrowser(cookies).AssertSignedIn();

        // Assert
        Versions().ShouldHaveSingleItem();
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
        emptyVault.Client.GetPropertiesOfSecretVersions(SecretName).ShouldHaveSingleItem();
    }

    [Test]
    public async Task SignIn_LogsNoKeyMaterial_WhenKeysAreInVault()
    {
        // Arrange
        await using var host = await PanelTestHost.Start(vault: _vault.Client);

        // Act
        var browser = await host.SignedInBrowser();

        // Assert
        AssertNotLogged(host, StoredKeyMaterial());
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
        AssertNotLogged(host, [Material]);
    }

    private static Guid RotateKey(PanelTestHost host)
    {
        var now = DateTimeOffset.UtcNow;
        var keys = host.Factory.Services.GetRequiredService<IKeyManager>();
        return keys.CreateNewKey(now, now.AddDays(90)).KeyId;
    }

    private static void AssertNotLogged(PanelTestHost host, IReadOnlyList<string> material)
    {
        material.ShouldNotBeEmpty();
        var texts = host.Logs().SelectMany(LogCapture.Texts).ToList();
        foreach (var value in material)
            texts.Where(text => text.Contains(value, StringComparison.Ordinal)).ShouldBeEmpty();
    }

    private async Task<IReadOnlyDictionary<string, string>> SignInAndStop(Func<PanelTestHost, Guid>? beforeStop = null)
    {
        await using var host = await PanelTestHost.Start(vault: _vault.Client);
        var browser = await host.SignedInBrowser();
        beforeStop?.Invoke(host);
        return browser.Cookies;
    }

    private List<SecretProperties> Versions() => [.. _vault.Client.GetPropertiesOfSecretVersions(SecretName)];

    private List<string> StoredKeyMaterial() =>
        [
            .. Versions()
                .Select(version => _vault.Client.GetSecret(SecretName, version.Version, CancellationToken.None))
                .SelectMany(secret => XElement.Parse(secret.Value.Value).Descendants("value"))
                .Select(value => value.Value),
        ];
}
