using System.Net;

namespace Brushka.Web.Host.IntegrationTests.SignIn;

public sealed class BackchannelTests
{
    [Test]
    public async Task SignIn_ReturnsToPanelWithFailure_WhenBackchannelIsUnreachable()
    {
        // Arrange
        Dictionary<string, string?> settings = new() { ["Oidc:BackchannelAddress"] = "http://127.0.0.1:1" };
        await using var host = await PanelTestHost.Start(settings);

        // Act
        using var response = await host.NewBrowser().Navigate("/auth/login");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location.ShouldNotBeNull().OriginalString.ShouldBe("/?signIn=failed");
        host.Provider.BackchannelCalls.ShouldBe(0);
    }
}
