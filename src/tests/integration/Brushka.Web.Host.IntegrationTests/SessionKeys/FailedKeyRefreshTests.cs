using System.Net;

namespace Brushka.Web.Host.IntegrationTests.SessionKeys;

public sealed class FailedKeyRefreshTests
{
    [Test]
    public async Task GetUser_KeepsSession_WhenFirstDecryptionFails()
    {
        // Arrange
        var keys = new UnreliableKeys();
        await using var host = await PanelTestHost.Start(keys: keys.Provider);
        var browser = await host.SignedInBrowser();
        keys.FailNextUnprotects(1);

        // Act
        using var response = await browser.Get("/auth/user");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
