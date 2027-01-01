using Brushka.E2ETests.Support.Stack;

namespace Brushka.Server.E2ETests.Checks;

public sealed class ClientAddressTests
{
    [TestCase("http://localhost:5090/signin-oidc?code=x", true)]
    [TestCase("http://localhost:5090", false)]
    [TestCase("http://localhost:50901/signin-oidc", false)]
    [TestCase("http://localhost:8080/oauth/v2/authorize", false)]
    public void IsClientUrl_ReturnsExpected_WhenUrlIsGiven(string url, bool expected)
    {
        // Act
        var result = ClientAddress.IsClientUrl(url);

        // Assert
        result.ShouldBe(expected);
    }
}
