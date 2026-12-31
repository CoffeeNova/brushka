using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace Brushka.Web.Host.IntegrationTests.SignIn;

public sealed class BackchannelTests
{
    private const string ProviderLogger = "Brushka.Web.Host.Provider.ProviderHttpLogger";

    [Test]
    public async Task SignIn_ReturnsToPanelWithFailure_WhenBackchannelIsUnreachable()
    {
        // Arrange
        await using var host = await PanelTestHost.Start(UnreachableBackchannel());

        // Act
        using var response = await host.NewBrowser().Navigate("/auth/login");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location.ShouldNotBeNull().OriginalString.ShouldBe("/?signIn=failed");
        host.Provider.BackchannelCalls.ShouldBe(0);
    }

    [Test]
    public async Task SignIn_LogsBackchannelHost_WhenBackchannelIsUnreachable()
    {
        // Arrange
        var settings = UnreachableBackchannel();
        settings[$"Logging:LogLevel:{ProviderLogger}"] = "Debug";
        await using var host = await PanelTestHost.Start(settings);

        // Act
        using var response = await host.NewBrowser().Navigate("/auth/login");

        // Assert
        var records = ProviderRecords(host);
        records.ShouldContain(record => record.Level == LogLevel.Debug);
        records.ShouldContain(record => record.Level == LogLevel.Warning);
        // The record of the start differs if the logger runs before the address is replaced.
        records.ShouldAllBe(record => record.GetStructuredStateValue("Host") == "localhost");
    }

    private static Dictionary<string, string?> UnreachableBackchannel() =>
        new() { ["Oidc:BackchannelAddress"] = "http://localhost:1" };

    private static List<FakeLogRecord> ProviderRecords(PanelTestHost host) =>
        [.. host.Logs().Where(record => LogCapture.IsFrom(record, ProviderLogger))];
}
