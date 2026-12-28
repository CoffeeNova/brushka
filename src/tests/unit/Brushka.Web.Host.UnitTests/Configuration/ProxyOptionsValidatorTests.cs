using Brushka.Web.Host.Configuration;

namespace Brushka.Web.Host.UnitTests.Configuration;

public sealed class ProxyOptionsValidatorTests
{
    [Test]
    public void Validate_Succeeds_WhenNoNetworkIsTrusted()
    {
        // Act
        var result = new ProxyOptionsValidator().Validate(name: null, new ProxyOptions());

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [TestCase("10.0.0.0/8")]
    [TestCase("::1/128")]
    public void Validate_Succeeds_WhenNetworkIsARange(string network)
    {
        // Arrange
        var options = new ProxyOptions { TrustedNetworks = [network] };

        // Act
        var result = new ProxyOptionsValidator().Validate(name: null, options);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [TestCase("10.0.0.0/33")]
    [TestCase("proxy")]
    public void Validate_Fails_WhenNetworkIsNotARange(string network)
    {
        // Arrange
        var options = new ProxyOptions { TrustedNetworks = ["10.0.0.0/8", network] };

        // Act
        var result = new ProxyOptionsValidator().Validate(name: null, options);

        // Assert
        result.Failures.ShouldNotBeNull().ShouldHaveSingleItem().ShouldContain("Proxy:TrustedNetworks");
    }
}
