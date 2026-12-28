using System.Net;
using System.Reflection;
using System.Text.Json;
using Brushka.Host.Builds;

namespace Brushka.Host.IntegrationTests.Builds;

public sealed class VersionEndpointTests
{
    // Nothing listens on this port, so a request that needed the database would fail.
    private const string ClosedDatabase = "Host=127.0.0.1;Port=1;Username=nobody;Database=none;Timeout=1";

    [Test]
    public async Task GetVersion_ReturnsCommit_WhenCallerIsAnonymous()
    {
        // Arrange
        await using var factory = new BrushkaFactory(ClosedDatabase);
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync(new Uri("/api/v1/version", UriKind.Relative));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var property = body.EnumerateObject().ShouldHaveSingleItem();
        property.Name.ShouldBe("commit");
        property.Value.GetString().ShouldBe(BuildCommit.Parse(HostVersion()));
    }

    private static string? HostVersion() =>
        typeof(BuildCommit).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
}
