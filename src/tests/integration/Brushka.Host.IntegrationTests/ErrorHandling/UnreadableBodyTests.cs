using System.Net;
using System.Text;
using Brushka.Host.IntegrationTests.Devices;
using Brushka.Host.IntegrationTests.Identity.Devices;
using Microsoft.Extensions.Logging;

namespace Brushka.Host.IntegrationTests.ErrorHandling;

// Development is the one environment where the framework throws on an unreadable body by default.
public sealed class UnreadableBodyTests
{
    private DeviceTokenTestHost _host = null!;

    [OneTimeSetUp]
    public async Task SetUp() => _host = await DeviceTokenTestHost.Create(environmentName: "Development");

    [OneTimeTearDown]
    public async Task TearDown() => await _host.DisposeAsync();

    [TestCase("""{"accounts":[{"sid":"S-1-5-21-1-2-3-1001","displayName":"Anna"}]}""")]
    [TestCase("""{"accounts":[{"sid":"S-1-5-21-1-2-3-1001","displayName":"Anna","isAdmin":"x"}]}""")]
    [TestCase("""{"accounts":""")]
    public async Task PutAccounts_ReturnsBadRequestAndLogsNoError_WhenBodyIsUnreadableInDevelopment(string body)
    {
        // Arrange
        var device = await RegisteredDevices.Register(_host, Guid.NewGuid());
        _host.ClearLogs();
        var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/devices/me/accounts")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };

        // Act
        using var response = await _host.Send(request, device.Token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        _host.Logs().ShouldNotContain(record => record.Level >= LogLevel.Error);
    }
}
