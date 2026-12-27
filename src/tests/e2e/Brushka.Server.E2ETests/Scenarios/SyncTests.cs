using System.Net;
using Brushka.Server.E2ETests.Api;
using Brushka.Server.E2ETests.Api.Models;
using static Brushka.Server.E2ETests.Scenarios.DeviceAccountSteps;
using static Brushka.Server.E2ETests.Scenarios.PolicySteps;

namespace Brushka.Server.E2ETests.Scenarios;

public sealed class SyncTests : FamilyApiTest
{
    private const string Sid = "S-1-5-21-1-2-3-1001";

    [Test]
    public async Task SRV_SYN_01_PostSync_ReturnsLimitsOfChild_WhenUsageIsUploaded()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var pc = await NewMappedPc(cancellationToken);
        await LimitChild(pc.ChildId, cancellationToken);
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

    // The start comes from the server, so a difference between its clock and ours does not matter.
    private static object Interval(DateTimeOffset startedAt) =>
        new
        {
            id = Guid.NewGuid(),
            sid = Sid,
            startedAt,
            durationMilliseconds = 1000,
        };

    private static async Task<ApiReply> Sync(
        PairedPc paired,
        CancellationToken cancellationToken,
        params object[] intervals
    )
    {
        var token = await paired.Pc.AccessToken(cancellationToken);
        return await Api.Post(ApiPaths.CurrentDeviceSync, token, new { intervals }, cancellationToken);
    }

    private static async Task<DateTimeOffset> ReadMappedSince(PairedPc paired, CancellationToken cancellationToken)
    {
        var reply = await Sync(paired, cancellationToken);
        var state = reply.Require(HttpStatusCode.OK, "Reading the state").Read<SyncResponse>();
        return state.Accounts.Single().MappedSince
            ?? throw new InvalidOperationException("The account has no mapping time.");
    }

    private static void AssertOnlyAccount(SyncResponse state, Guid childId)
    {
        var account = state.Accounts.ShouldHaveSingleItem();
        account.Sid.ShouldBe(Sid);
        account.ChildId.ShouldBe(childId);
    }

    private async Task<MappedPc> NewMappedPc(CancellationToken cancellationToken)
    {
        var childId = await FamilySetup.AddChild(Api, Owner, "Masha", cancellationToken);
        var paired = await Pair(Owner, "Laptop", cancellationToken);
        var accountId = await ReportOne(Owner, paired, Sid, cancellationToken);
        await MapRequired(Owner, paired, accountId, childId, cancellationToken);
        return new MappedPc(paired, accountId, childId);
    }

    private async Task LimitChild(Guid childId, CancellationToken cancellationToken)
    {
        var tag = await ReadTag(Owner.Parent, childId, cancellationToken);
        var reply = await Save(Owner.Parent, childId, tag, Body(120), cancellationToken);
        reply.Require(HttpStatusCode.OK, "Saving a policy");
    }

    private sealed record MappedPc(PairedPc Paired, Guid AccountId, Guid ChildId);
}
