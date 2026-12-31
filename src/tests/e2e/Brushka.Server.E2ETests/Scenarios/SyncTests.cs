using System.Net;
using Brushka.Server.E2ETests.Api;
using Brushka.Server.E2ETests.Api.Models;
using static Brushka.Server.E2ETests.Scenarios.DeviceAccountSteps;
using static Brushka.Server.E2ETests.Scenarios.SyncSteps;

namespace Brushka.Server.E2ETests.Scenarios;

public sealed class SyncTests : FamilyApiTest
{
    [Test]
    public async Task SRV_SYN_01_PostSync_ReturnsLimitsOfChild_WhenUsageIsUploaded()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var pc = await NewMappedPc(cancellationToken);
        await LimitChild(pc, cancellationToken);
        var interval = Interval(await ReadMappedSince(pc.Paired, cancellationToken));

        // Act
        var reply = await Sync(pc.Paired, cancellationToken, interval);

        // Assert
        reply.Status.ShouldBe(HttpStatusCode.OK);
        var state = reply.Read<SyncResponse>();
        state.RejectedIntervals.ShouldBeEmpty();
        state.TimeZone.ShouldBe("Europe/Berlin");
        AssertOnlyAccount(state, pc.ChildId);
        var child = state.Children.ShouldHaveSingleItem();
        child.ChildId.ShouldBe(pc.ChildId);
        child.SharedLimits.Count.ShouldBe(7);
        child.SharedLimits.Values.ShouldAllBe(minutes => minutes == 120);
    }

    [Test]
    public async Task SRV_SYN_02_PostSync_RejectsNothing_WhenUploadIsRepeated()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var pc = await NewMappedPc(cancellationToken);
        var interval = Interval(await ReadMappedSince(pc.Paired, cancellationToken));
        var first = await Sync(pc.Paired, cancellationToken, interval);
        first.Require(HttpStatusCode.OK, "The first upload").Read<SyncResponse>().RejectedIntervals.ShouldBeEmpty();

        // Act
        var reply = await Sync(pc.Paired, cancellationToken, interval);

        // Assert
        reply.Status.ShouldBe(HttpStatusCode.OK);
        reply.Read<SyncResponse>().RejectedIntervals.ShouldBeEmpty();
    }

    [Test]
    public async Task SRV_SYN_03_PostSync_RejectsEarlierUsage_WhenAccountIsMappedToOtherChild()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var pc = await NewMappedPc(cancellationToken);
        var interval = Interval(await ReadMappedSince(pc.Paired, cancellationToken));
        var otherChildId = await FamilySetup.AddChild(Api, Owner, "Petya", cancellationToken);
        await MapRequired(Owner, pc.Paired, pc.AccountId, otherChildId, cancellationToken);

        // Act
        var reply = await Sync(pc.Paired, cancellationToken, interval);

        // Assert
        reply.Status.ShouldBe(HttpStatusCode.OK);
        var state = reply.Read<SyncResponse>();
        state.RejectedIntervals.ShouldHaveSingleItem().Reason.ShouldBe("beforeMapping");
        AssertOnlyAccount(state, otherChildId);
    }

    [Test]
    public async Task SRV_SYN_04_PostSync_ShowsSyncTime_WhenPcSyncsFirstTime()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var pc = await NewMappedPc(cancellationToken);
        var before = await ReadSyncTime(pc, cancellationToken);
        before.ShouldBeNull();

        // Act
        var reply = await Sync(pc.Paired, cancellationToken);

        // Assert
        reply.Status.ShouldBe(HttpStatusCode.OK);
        var after = await ReadSyncTime(pc, cancellationToken);
        after.ShouldNotBeNull();
    }

    private async Task<DateTimeOffset?> ReadSyncTime(MappedPc pc, CancellationToken cancellationToken)
    {
        var reply = await Get(Owner.Parent, ApiPaths.FamilyDevices(Owner.FamilyId), cancellationToken);
        var devices = reply.Require(HttpStatusCode.OK, "Listing the devices").Read<DeviceResponse[]>();
        return devices.Single(device => device.Id == pc.Paired.DeviceId).LastSyncAt;
    }

    private static void AssertOnlyAccount(SyncResponse state, Guid childId)
    {
        var account = state.Accounts.ShouldHaveSingleItem();
        account.Sid.ShouldBe(Sid);
        account.ChildId.ShouldBe(childId);
    }
}
