using System.Net;

namespace Brushka.Web.Host.IntegrationTests.SessionKeys;

public sealed class FailedKeyRefreshTests
{
    [TestCase(1, HttpStatusCode.OK)]
    [TestCase(2, HttpStatusCode.Unauthorized)]
    public async Task GetUser_ReadsCookieTwice_WhenKeysFail(int failures, HttpStatusCode expected)
    {
        // Arrange
        var keys = new UnreliableKeys();
        await using var host = await PanelTestHost.Start(keys: keys.Provider);
        var browser = await host.SignedInBrowser();
        keys.FailNextUnprotects(failures);

        // Act
        using var response = await browser.Get("/auth/user");

        // Assert
        response.StatusCode.ShouldBe(expected);
    }
}
