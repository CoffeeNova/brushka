using Brushka.Web.Host.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Brushka.Web.Host.UnitTests.Configuration;

public sealed class SessionKeysOptionsValidatorTests
{
    private const string Vault = "https://keys.vault.azure.net";
    private const string ClientId = "7c0f7d2e-52a5-4d0e-9a53-0d6a5a3f1b11";

    [Test]
    public void Validate_Succeeds_WhenBothAreSet([Values("Production", "Development")] string environment)
    {
        // Act
        var result = Validate(environment, Vault, ClientId);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Test]
    public void Validate_Succeeds_WhenBothAreMissingInDevelopment(
        [Values(null, "")] string? vaultUri,
        [Values(null, "")] string? clientId
    )
    {
        // Act
        var result = Validate("Development", vaultUri, clientId);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Test]
    public void Validate_Fails_WhenBothAreMissingOutsideDevelopment(
        [Values("Production", "Testing")] string environment,
        [Values(null, "")] string? vaultUri,
        [Values(null, "")] string? clientId
    )
    {
        // Act
        var result = Validate(environment, vaultUri, clientId);

        // Assert
        AssertFails(result, "SessionKeys:VaultUri");
    }

    [Test]
    public void Validate_Fails_WhenVaultUriIsNotAnHttpsOrigin(
        [Values("Production", "Development")] string environment,
        [Values("http://keys.test", "keys.test", "https://keys.test/path")] string vaultUri
    )
    {
        // Act
        var result = Validate(environment, vaultUri, ClientId);

        // Assert
        AssertFails(result, "SessionKeys:VaultUri");
    }

    [Test]
    public void Validate_Fails_WhenClientIdIsNotAGuid(
        [Values("Production", "Development")] string environment,
        [Values(null, "", "web")] string? clientId
    )
    {
        // Act
        var result = Validate(environment, Vault, clientId);

        // Assert
        AssertFails(result, "SessionKeys:ManagedIdentityClientId");
    }

    [Test]
    public void Validate_Fails_WhenOnlyClientIdIsSet([Values("Production", "Development")] string environment)
    {
        // Act
        var result = Validate(environment, vaultUri: null, ClientId);

        // Assert
        AssertFails(result, "SessionKeys:VaultUri");
    }

    private static void AssertFails(ValidateOptionsResult result, string key) =>
        result.Failures.ShouldNotBeNull().ShouldHaveSingleItem().ShouldStartWith(key);

    private static ValidateOptionsResult Validate(string environmentName, string? vaultUri, string? clientId)
    {
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(environmentName);
        var options = new SessionKeysOptions { VaultUri = vaultUri, ManagedIdentityClientId = clientId };
        return new SessionKeysOptionsValidator(environment).Validate(name: null, options);
    }
}
