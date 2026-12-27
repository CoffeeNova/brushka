using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Brushka.Web.Host.IntegrationTests.Forwarding;

public sealed class TrustedProxyTests
{
    private static readonly string[] _loopback = ["127.0.0.0/8", "::1/128"];

    [TestCase("203.0.113.9")]
    [TestCase("198.51.100.1, 203.0.113.9")]
    public async Task GetApi_SendsLastForwardedAddress_WhenSenderIsTrusted(string forwarded)
    {
        // Arrange
        await using var host = await PanelTestHost.Start(Trust(_loopback));
        var browser = await host.SignedInBrowser();

        // Act
        await GetApi(browser, forwarded);

        // Assert
        var received = host.Api.Requests.ShouldHaveSingleItem();
        received.Header("X-Forwarded-For").ShouldBe("203.0.113.9");
        received.Header("X-Original-For").ShouldBeNullOrEmpty();
    }

    [Test]
    public async Task GetApi_SendsConnectionAddress_WhenSenderIsNotTrusted()
    {
        // Arrange
        await using var host = await PanelTestHost.Start(Trust("10.0.0.0/8"));
        var browser = await host.SignedInBrowser();

        // Act
        await GetApi(browser, "203.0.113.9");

        // Assert
        host.Api.Requests.ShouldHaveSingleItem().Header("X-Forwarded-For").ShouldBeOneOf("127.0.0.1", "::1");
    }

    [Test]
    public async Task GetApi_LogsNoAddress_WhenProviderEnablesDebug()
    {
        // Arrange
        const string Address = "203.0.113.88-invalid";
        var settings = Trust(_loopback);
        settings["Logging:Fake:LogLevel:Microsoft.AspNetCore.HttpOverrides.ForwardedHeadersMiddleware"] = "Debug";
        await using var host = await PanelTestHost.Start(settings);
        var browser = await host.SignedInBrowser();

        // Act
        await GetApi(browser, Address);

        // Assert
        host.Logs().SelectMany(LogCapture.Texts).Where(text => text.Contains(Address)).ShouldBeEmpty();
    }

    [TestCase("0.0.0.0/0")]
    [TestCase("::/0")]
    public async Task Start_LogsWarning_WhenAllNetworksAreTrusted(string network)
    {
        // Arrange
        await using var factory = new PanelHostFactory(Trust(network));

        // Act
        factory.StartServer();

        // Assert
        factory
            .Logs()
            .ShouldContain(record => record.Level == LogLevel.Warning && record.Message.Contains("trusted proxy"));
    }

    [Test]
    public async Task Start_Throws_WhenTrustedNetworkIsInvalid()
    {
        // Arrange
        await using var factory = new PanelHostFactory(Trust("10.0.0.0/33"));

        // Act and Assert
        Should.Throw<OptionsValidationException>(factory.StartServer).Message.ShouldContain("Proxy:TrustedNetworks");
    }

    private static Dictionary<string, string?> Trust(params string[] networks) =>
        networks
            .Index()
            .ToDictionary(network => $"Proxy:TrustedNetworks:{network.Index}", string? (network) => network.Item);

    private static async Task GetApi(PanelBrowser browser, string forwarded)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/families");
        request.Headers.TryAddWithoutValidation("X-Forwarded-For", forwarded);
        using var response = await browser.Send(request);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
