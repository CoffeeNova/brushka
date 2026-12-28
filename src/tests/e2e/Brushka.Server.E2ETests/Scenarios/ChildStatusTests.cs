using System.Net;
using Brushka.Server.E2ETests.Api;
using Brushka.Server.E2ETests.Api.Models;
using static Brushka.Server.E2ETests.Scenarios.SyncSteps;

namespace Brushka.Server.E2ETests.Scenarios;

public sealed class ChildStatusTests : FamilyApiTest
{
    [Test]
    public async Task SRV_CST_01_GetStatus_ReturnsTimeLeft_WhenUsageIsUploaded()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var pc = await NewMappedPc(cancellationToken);
        await LimitChild(pc, cancellationToken);
        await Upload(pc, Interval(await ReadMappedSince(pc.Paired, cancellationToken)), cancellationToken);

        // Act
        var reply = await Get(Owner.Parent, ApiPaths.ChildStatus(pc.ChildId), cancellationToken);

        // Assert
        reply.Status.ShouldBe(HttpStatusCode.OK);
        var status = reply.Read<ChildStatusResponse>();
        status.UsedSeconds.ShouldBe(1);
        status.Devices.ShouldBe([new DeviceStatusResponse(pc.Paired.DeviceId, 1, false, 7199, true)]);
    }

    [Test]
    public async Task SRV_CST_02_GetStatus_CountsOnce_WhenUploadIsRepeated()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var pc = await NewMappedPc(cancellationToken);
        var interval = Interval(await ReadMappedSince(pc.Paired, cancellationToken));
        await Upload(pc, interval, cancellationToken);
        await Upload(pc, interval, cancellationToken);

        // Act
        var reply = await Get(Owner.Parent, ApiPaths.ChildStatus(pc.ChildId), cancellationToken);

        // Assert
        reply.Status.ShouldBe(HttpStatusCode.OK);
        var status = reply.Read<ChildStatusResponse>();
        status.UsedSeconds.ShouldBe(1);
        status.Devices.ShouldBe([new DeviceStatusResponse(pc.Paired.DeviceId, 1, true, null, true)]);
    }

    private static async Task Upload(MappedPc pc, object interval, CancellationToken cancellationToken)
    {
        var reply = await Sync(pc.Paired, cancellationToken, interval);
        var state = reply.Require(HttpStatusCode.OK, "Uploading usage").Read<SyncResponse>();
        state.RejectedIntervals.ShouldBeEmpty();
    }
}
