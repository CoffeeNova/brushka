using System.Net;
using System.Text.Json.Nodes;
using Brushka.Host.IntegrationTests.Families;
using Brushka.Host.IntegrationTests.Identity.Devices;

namespace Brushka.Host.IntegrationTests.Devices;

public sealed class GetDeviceTests
{
    private DeviceTokenTestHost _host = null!;

    [OneTimeSetUp]
    public async Task SetUp() => _host = await DeviceTokenTestHost.Create();

    [OneTimeTearDown]
    public async Task TearDown() => await _host.DisposeAsync();

    [Test]
    public async Task GetDevice_ReturnsNamedDevice_WhenFamilyHasTwo()
    {
        // Arrange
        var familyId = Guid.NewGuid();
        var parent = await _host.CreateMemberParent(familyId);
        var named = await RegisteredDevices.Register(_host, familyId);
        await RegisteredDevices.Register(_host, familyId);
        _host.ClearLogs();

        // Act
        using var response = await _host.Send(Request(named.DeviceId), parent.Token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var device = await FamilyApi.Read<JsonObject>(response);
        device["id"]!.GetValue<Guid>().ShouldBe(named.DeviceId);
        device["name"]!.GetValue<string>().ShouldBe(RegisteredDevices.Name);
        device["lastSyncAt"].ShouldBeNull();
        _host.ShouldNotLogAny([RegisteredDevices.Name]);
    }

    [Test]
    public async Task GetDevice_ReturnsNotFound_WhenParentIsOfOtherFamily()
    {
        // Arrange
        var device = await RegisteredDevices.Register(_host, Guid.NewGuid());

        // Act and Assert
        await _host.AssertNotFoundForOtherFamilyParent(() => Request(device.DeviceId));
    }

    [Test]
    public async Task GetDevice_ReturnsUnauthorized_WhenCallerIsDevice()
    {
        // Arrange
        var device = await RegisteredDevices.Register(_host, Guid.NewGuid());

        // Act
        using var response = await _host.Send(Request(device.DeviceId), device.Token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task GetDevice_ReturnsUnauthorized_WhenNoToken()
    {
        // Arrange
        using var request = Request(Guid.NewGuid());

        // Act
        using var response = await _host.Client.SendAsync(request, Cancellation);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task GetDevice_ReturnsForbidden_WhenParentHasNoAccount()
    {
        // Arrange
        var token = _host.Issuer.Issue(Guid.NewGuid().ToString());

        // Act
        using var response = await _host.Send(Request(Guid.NewGuid()), token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private static HttpRequestMessage Request(Guid deviceId) => new(HttpMethod.Get, AccountApi.DevicePath(deviceId));
}
