using System.Net;
using Brushka.Server.E2ETests.Api;
using Brushka.Server.E2ETests.Api.Models;

namespace Brushka.Server.E2ETests.Scenarios;

public sealed class ParentDeviceTests : TwoFamiliesApiTest
{
    private PairedPc? _paired;

    [OneTimeSetUp]
    public async Task PairDevice()
    {
        _paired = await Pair(Owner, "Laptop", TestContext.CurrentContext.CancellationToken);
    }

    [Test]
    public async Task SRV_DEV_04_GetDevice_ReturnsDevice_WhenParentIsOfFamily()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;

        // Act
        var reply = await Get(Owner.Parent, ApiPaths.Device(Paired.DeviceId), cancellationToken);

        // Assert
        reply.Status.ShouldBe(HttpStatusCode.OK);
        var device = reply.Read<DeviceResponse>();
        device.Id.ShouldBe(Paired.DeviceId);
        device.Name.ShouldBe("Laptop");
    }

    [Test]
    public async Task SRV_DEV_04_GetDevice_ReturnsNotFound_WhenParentIsOfOtherFamily()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;

        // Act
        var reply = await Get(OtherOwner.Parent, ApiPaths.Device(Paired.DeviceId), cancellationToken);

        // Assert
        reply.Status.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task SRV_DEV_04_GetDevice_ReturnsUnauthorized_WhenCallerIsDevice()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var token = await Paired.Pc.AccessToken(cancellationToken);

        // Act
        var reply = await Api.Get(ApiPaths.Device(Paired.DeviceId), token, cancellationToken);

        // Assert
        reply.Status.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private PairedPc Paired => _paired ?? throw new InvalidOperationException("The device is not paired.");
}
