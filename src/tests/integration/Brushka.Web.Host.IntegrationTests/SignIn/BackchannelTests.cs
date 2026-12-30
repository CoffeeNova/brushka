using System.Net;
using Microsoft.Extensions.Logging;

namespace Brushka.Web.Host.IntegrationTests.SignIn;

public sealed class BackchannelTests
{
    [Test]
    public async Task SignIn_ReturnsToPanelWithFailure_WhenBackchannelIsUnreachable()
    {
        // Arrange
        Dictionary<string, string?> settings = new()
        {
            ["Oidc:BackchannelAddress"] = "http://localhost:1",
            ["Logging:LogLevel:Brushka.Web.Host.Provider.ProviderHttpLogger"] = "Debug",
        };
        await using var host = await PanelTestHost.Start(settings);

        // Act
        using var response = await host.NewBrowser().Navigate("/auth/login");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location.ShouldNotBeNull().OriginalString.ShouldBe("/?signIn=failed");
        host.Provider.BackchannelCalls.ShouldBe(0);
        var records = host.Logs()
            .Where(record => LogCapture.IsFrom(record, "Brushka.Web.Host.Provider.ProviderHttpLogger"))
            .ToList();
        records.ShouldContain(record => record.Level == LogLevel.Debug);
        records.ShouldContain(record => record.Level == LogLevel.Warning);
        // The record of the start differs if the logger runs before the address is replaced.
        records.ShouldAllBe(record => record.GetStructuredStateValue("Host") == "localhost");
    }
}
