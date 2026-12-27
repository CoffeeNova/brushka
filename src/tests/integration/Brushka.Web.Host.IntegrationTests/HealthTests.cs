using System.Net;
using Brushka.Web.Host.IntegrationTests.SessionKeys;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Web.Host.IntegrationTests;

public sealed class HealthTests
{
    private static readonly Uri _live = new("/health/live", UriKind.Relative);
    private static readonly Uri _ready = new("/health/ready", UriKind.Relative);

    private UnreliableKeys _keys;
    private PanelHostFactory _factory;
    private HttpClient _client;

    [SetUp]
    public void StartHost()
    {
        _keys = new UnreliableKeys();
        _factory = new PanelHostFactory(configureServices: services => services.AddSingleton(_keys.Provider));
        _client = _factory.CreateClient();
    }

    [TearDown]
    public async Task StopHost()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Test]
    public async Task GetLive_ReturnsOk_WhenHostRuns()
    {
        // Act
        using var response = await _client.GetAsync(_live);

        // Assert
        await AssertStatus(response, HttpStatusCode.OK, "Healthy");
    }

    [Test]
    public async Task GetReady_ReturnsOk_WhenKeysAreUsable()
    {
        // Act
        using var response = await _client.GetAsync(_ready);

        // Assert
        await AssertStatus(response, HttpStatusCode.OK, "Healthy");
    }

    [Test]
    public async Task GetReady_ReturnsServiceUnavailable_WhenKeysAreUnusable()
    {
        // Arrange
        _keys.StopWorking();

        // Act
        using var response = await _client.GetAsync(_ready);

        // Assert
        await AssertStatus(response, HttpStatusCode.ServiceUnavailable, "Unhealthy");
    }

    [Test]
    public async Task GetLive_ReturnsOk_WhenKeysAreUnusable()
    {
        // Arrange
        _keys.StopWorking();

        // Act
        using var response = await _client.GetAsync(_live);

        // Assert
        await AssertStatus(response, HttpStatusCode.OK, "Healthy");
    }

    private static async Task AssertStatus(HttpResponseMessage response, HttpStatusCode status, string body)
    {
        response.StatusCode.ShouldBe(status);
        var text = await response.Content.ReadAsStringAsync();
        text.ShouldBe(body);
    }
}
