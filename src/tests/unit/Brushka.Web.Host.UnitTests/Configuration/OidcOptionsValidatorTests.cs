using Brushka.Web.Host.Configuration;
using Microsoft.Extensions.Options;

namespace Brushka.Web.Host.UnitTests.Configuration;

public sealed class OidcOptionsValidatorTests
{
    private const string Secret = "secret-5b1f";

    [Test]
    public void Validate_Succeeds_WhenValuesAreLocal()
    {
        // Act
        var result = Validate();

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Test]
    public void Validate_Succeeds_WhenAuthorityIsHttpsAndInsecureHttpIsNotAllowed()
    {
        // Act
        var result = Validate(authority: "https://id.test", allowInsecureHttp: false);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("/relative")]
    [TestCase("ftp://id.test")]
    public void Validate_Fails_WhenAuthorityIsNotAnHttpAddress(string? authority)
    {
        // Act
        var result = Validate(authority: authority);

        // Assert
        AssertFails(result, "Oidc:Authority");
    }

    [Test]
    public void Validate_Fails_WhenAuthorityIsHttpAndInsecureHttpIsNotAllowed()
    {
        // Act
        var result = Validate(allowInsecureHttp: false);

        // Assert
        AssertFails(result, "Oidc:Authority");
    }

    [Test]
    public void Validate_Succeeds_WhenAuthorityHasPath()
    {
        // Act
        var result = Validate(authority: "https://id.test/tenant", allowInsecureHttp: false);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [TestCase("https://id.test?tenant=private-value")]
    [TestCase("https://id.test#private-value")]
    [TestCase("https://user:private-value@id.test")]
    public void Validate_Fails_WhenAuthorityHasQueryFragmentOrUserInfo(string authority)
    {
        // Act
        var result = Validate(authority: authority);

        // Assert
        AssertFails(result, "Oidc:Authority");
        result.FailureMessage.ShouldNotBeNull().ShouldNotContain("private-value");
    }

    [Test]
    public void Validate_ReportsBothProblems_WhenAuthorityIsHttpAndHasQuery()
    {
        // Act
        var result = Validate(authority: "http://id.test?tenant=x", allowInsecureHttp: false);

        // Assert
        string[] expected =
        [
            "Oidc:Authority must use https unless Oidc:AllowInsecureHttp is true.",
            "Oidc:Authority must not contain a query, fragment, or user information.",
        ];
        result.Failures.ShouldBe(expected);
    }

    [TestCase(null)]
    [TestCase("")]
    public void Validate_Fails_WhenClientIdIsMissing(string? clientId)
    {
        // Act
        var result = Validate(clientId: clientId);

        // Assert
        AssertFails(result, "Oidc:ClientId");
    }

    [TestCase(null)]
    [TestCase("")]
    public void Validate_Fails_WhenClientSecretIsMissing(string? clientSecret)
    {
        // Act
        var result = Validate(clientSecret: clientSecret);

        // Assert
        AssertFails(result, "Oidc:ClientSecret");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("scope other")]
    public void Validate_Fails_WhenAudienceScopeIsNotOneScope(string? audienceScope)
    {
        // Act
        var result = Validate(audienceScope: audienceScope);

        // Assert
        AssertFails(result, "Oidc:AudienceScope");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("http://identity-proxy:8080")]
    public void Validate_Succeeds_WhenBackchannelAddressIsUnsetOrAnOrigin(string? backchannelAddress)
    {
        // Act
        var result = Validate(backchannelAddress: backchannelAddress);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Test]
    public void Validate_Fails_WhenBackchannelAddressIsSetAndInsecureHttpIsNotAllowed(
        [Values("http://identity-proxy:8080", "https://identity-proxy")] string backchannelAddress
    )
    {
        // Act
        var result = Validate("https://id.test", allowInsecureHttp: false, backchannelAddress: backchannelAddress);

        // Assert
        AssertFails(result, "Oidc:BackchannelAddress");
    }

    [TestCase("http://identity-proxy:8080/path")]
    [TestCase("identity-proxy")]
    public void Validate_Fails_WhenBackchannelAddressIsNotAnOrigin(string backchannelAddress)
    {
        // Act
        var result = Validate(backchannelAddress: backchannelAddress);

        // Assert
        AssertFails(result, "Oidc:BackchannelAddress");
    }

    private static void AssertFails(ValidateOptionsResult result, string key)
    {
        result.Failures.ShouldNotBeNull().ShouldHaveSingleItem().ShouldContain(key);
        result.FailureMessage.ShouldNotBeNull().ShouldNotContain(Secret);
    }

    private static ValidateOptionsResult Validate(
        string? authority = "http://localhost:8080",
        string? clientId = "web-panel",
        string? clientSecret = Secret,
        string? audienceScope = "urn:test:audience",
        bool allowInsecureHttp = true,
        string? backchannelAddress = null
    )
    {
        var options = new OidcOptions
        {
            Authority = authority!,
            ClientId = clientId!,
            ClientSecret = clientSecret!,
            AudienceScope = audienceScope!,
            AllowInsecureHttp = allowInsecureHttp,
            BackchannelAddress = backchannelAddress,
        };
        return new OidcOptionsValidator().Validate(name: null, options);
    }
}
