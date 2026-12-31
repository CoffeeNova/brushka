using System.Net;
using System.Text.Json.Nodes;
using Brushka.Host.IntegrationTests.Devices;
using Brushka.Host.IntegrationTests.Families;
using Brushka.Host.IntegrationTests.Identity.Devices;
using Brushka.Host.IntegrationTests.Migrations;
using Brushka.Host.IntegrationTests.Policies;
using Brushka.Shared.Contracts.Devices;
using Brushka.Shared.Contracts.Policies;
using Brushka.Shared.Contracts.Sync;
using Brushka.Usage.Domain.Intervals;

namespace Brushka.Host.IntegrationTests.Usage;

public sealed class SyncTests
{
    private const string OtherSid = "S-1-5-21-1-2-3-1002";
    private const long Minute = 60_000;
    private DeviceTokenTestHost _host = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        _host = await DeviceTokenTestHost.Create();
        _host.Issuer.EmailVerified = true;
    }

    [OneTimeTearDown]
    public async Task TearDown() => await _host.DisposeAsync();

    [Test]
    public async Task PostSync_StoresUsageAndReturnsState_WhenIntervalIsValid()
    {
        // Arrange
        var pc = await CreatePc();
        await SavePolicy(pc, shared: 120, device: 60);
        var startedAt = DateTimeOffset.UtcNow.AddMinutes(-10).ToOffset(TimeSpan.FromHours(2));

        // Act
        var state = await SyncApi.Sync(_host, pc.Token, SyncApi.Interval(startedAt: startedAt));

        // Assert
        state.ServerTime.ShouldBe(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
        state.TimeZone.ShouldBe("Europe/Berlin");
        state.Accounts.ShouldBe([new SyncAccount(SyncApi.Sid, pc.Child.ChildId, SyncApi.MappedSince)]);
        AssertLimits(state.Children.ShouldHaveSingleItem(), pc.Child.ChildId, version: 1, device: 60, shared: 120);
        state.RejectedIntervals.ShouldBeEmpty();
        var intervals = await Intervals(pc.Child);
        var stored = intervals.ShouldHaveSingleItem();
        stored.StartedAt.ShouldBe(startedAt, TimeSpan.FromMilliseconds(1));
        stored.DeviceAccountId.ShouldBe(pc.Account.Id);
        await AssertTotal(pc.Child, Minute);
    }

    [Test]
    public async Task PostSync_ReturnsUnlimited_WhenChildHasNoPolicyAndNothingIsUploaded()
    {
        // Arrange
        var pc = await CreatePc();

        // Act
        var state = await SyncApi.Sync(_host, pc.Token);

        // Assert
        AssertLimits(state.Children.ShouldHaveSingleItem(), pc.Child.ChildId, version: 0, device: null, shared: null);
        state.RejectedIntervals.ShouldBeEmpty();
    }

    [Test]
    public async Task PostSync_CountsOnce_WhenRequestIsRepeated()
    {
        // Arrange
        var pc = await CreatePc();
        var interval = SyncApi.Interval();
        await SyncApi.Sync(_host, pc.Token, interval.DeepClone());

        // Act
        var state = await SyncApi.Sync(_host, pc.Token, interval);

        // Assert
        state.RejectedIntervals.ShouldBeEmpty();
        var stored = await Intervals(pc.Child);
        stored.ShouldHaveSingleItem();
        await AssertTotal(pc.Child, Minute);
    }

    [Test]
    public async Task PostSync_CountsOnce_WhenEqualRequestsRunInParallel()
    {
        // Arrange
        var pc = await CreatePc();
        var interval = SyncApi.Interval();
        var holder = await StoredUsage.Lock(_host.Factory.Services, pc.Child.FamilyId);

        // Act
        var first = SyncApi.Sync(_host, pc.Token, interval.DeepClone());
        var second = SyncApi.Sync(_host, pc.Token, interval.DeepClone());
        await DatabaseInspector.WaitUntilBlocked(
            _host.Database.ConnectionString,
            2,
            TestContext.CurrentContext.CancellationToken
        );
        await holder.DisposeAsync();
        await Task.WhenAll(first, second);

        // Assert
        var stored = await Intervals(pc.Child);
        stored.ShouldHaveSingleItem();
        await AssertTotal(pc.Child, Minute);
    }

    [Test]
    public async Task PostSync_AddsToTotal_WhenSecondIntervalFollows()
    {
        // Arrange
        var pc = await CreatePc();
        var start = DateTimeOffset.UtcNow.AddMinutes(-10);
        await SyncApi.Sync(_host, pc.Token, SyncApi.Interval(startedAt: start));

        // Act
        await SyncApi.Sync(_host, pc.Token, SyncApi.Interval(startedAt: start.AddMinutes(1)));

        // Assert
        var stored = await Intervals(pc.Child);
        stored.Count.ShouldBe(2);
        await AssertTotal(pc.Child, 2 * Minute);
    }

    [Test]
    public async Task PostSync_RejectsOnlyBadIntervals_WhenBatchIsMixed()
    {
        // Arrange
        var pc = await CreatePc();
        await StoredAccounts.ForgetMappedSince(_host.Database.ConnectionString, pc.Account.Id);
        var valid = SyncApi.Interval();
        JsonObject[] bad =
        [
            SyncApi.Interval(sid: string.Empty),
            SyncApi.Interval(duration: 0),
            SyncApi.Interval(startedAt: DateTimeOffset.UtcNow.AddHours(1)),
            SyncApi.Interval(startedAt: DateTimeOffset.UtcNow.AddDays(-91)),
        ];
        var badIds = bad.Select(interval => interval["id"]!.GetValue<Guid>()).ToList();

        // Act
        var state = await SyncApi.Sync(_host, pc.Token, [valid, .. bad]);

        // Assert
        state.Accounts.ShouldBe([new SyncAccount(SyncApi.Sid, pc.Child.ChildId, null)]);
        state.RejectedIntervals.ShouldBe([
            new SyncRejectedInterval(badIds[0], "notMapped"),
            new SyncRejectedInterval(badIds[1], "invalid"),
            new SyncRejectedInterval(badIds[2], "inFuture"),
            new SyncRejectedInterval(badIds[3], "tooOld"),
        ]);
        var stored = await Intervals(pc.Child);
        stored.ShouldHaveSingleItem().IntervalId.ShouldBe(valid["id"]!.GetValue<Guid>());
    }

    [Test]
    public async Task PostSync_RejectsSid_WhenAccountIsOfOtherPcInFamily()
    {
        // Arrange
        var own = await PolicyApi.CreateChild(_host);
        var other = await AddSibling(own);
        var pc = await CreatePcBesideOther(own, other);

        // Act
        var state = await SyncApi.Sync(_host, pc.Token, SyncApi.Interval());

        // Assert
        await AssertSidRejected(state, own, other);
    }

    [Test]
    public async Task PostSync_RejectsSid_WhenAccountIsOfOtherFamily()
    {
        // Arrange
        var own = await PolicyApi.CreateChild(_host);
        var other = await PolicyApi.CreateChild(_host);
        var pc = await CreatePcBesideOther(own, other);

        // Act
        var state = await SyncApi.Sync(_host, pc.Token, SyncApi.Interval());

        // Assert
        await AssertSidRejected(state, own, other);
    }

    [Test]
    public async Task PostSync_RejectsEarlierUsage_WhenAccountIsMappedToOtherChild()
    {
        // Arrange
        var pc = await CreatePc();
        var sibling = await AddSibling(pc.Child);
        var startedAt = DateTimeOffset.UtcNow.AddMinutes(-10);
        await AccountApi.Map(_host, pc.Child.Owner, pc.Account, sibling.ChildId);

        // Act
        var state = await SyncApi.Sync(_host, pc.Token, SyncApi.Interval(startedAt: startedAt));

        // Assert
        state.RejectedIntervals.ShouldHaveSingleItem().Reason.ShouldBe("beforeMapping");
        var account = state.Accounts.ShouldHaveSingleItem();
        account.ChildId.ShouldBe(sibling.ChildId);
        account.MappedSince.ShouldNotBeNull().ShouldBeGreaterThan(startedAt);
        await AssertNothingStored(pc.Child);
        await AssertNothingStored(sibling);
    }

    [Test]
    public async Task PostSync_StoresServerTime_WhenNothingIsUploaded()
    {
        // Arrange
        var pc = await CreatePc();
        var other = await RegisteredDevices.Register(_host, pc.Child.FamilyId);

        // Act
        var state = await SyncApi.Sync(_host, pc.Token);

        // Assert
        var devices = await ListDevices(pc.Child);
        var synced = devices.Single(device => device.Id == pc.Account.DeviceId);
        synced.LastSyncAt.ShouldNotBeNull().ShouldBe(state.ServerTime, TimeSpan.FromMilliseconds(1));
        devices.Single(device => device.Id == other.DeviceId).LastSyncAt.ShouldBeNull();
    }

    private static void AssertLimits(SyncChild child, Guid childId, int version, int? device, int? shared)
    {
        child.ChildId.ShouldBe(childId);
        child.PolicyVersion.ShouldBe(version);
        child.DeviceLimits.ShouldBe(EveryDay(device));
        child.SharedLimits.ShouldBe(EveryDay(shared));
        child.Grants.ShouldBeEmpty();
    }

    private static WeekdayLimits EveryDay(int? minutes) =>
        new(minutes, minutes, minutes, minutes, minutes, minutes, minutes);

    private async Task<SyncPc> CreatePc() => await SyncApi.CreatePc(_host, await PolicyApi.CreateChild(_host));

    // Only the PC of the other child has the default SID.
    private async Task<SyncPc> CreatePcBesideOther(PolicyChild own, PolicyChild other)
    {
        var pc = await SyncApi.CreatePc(_host, own, OtherSid);
        await SyncApi.CreatePc(_host, other);
        return pc;
    }

    private async Task AssertSidRejected(SyncResponse state, PolicyChild own, PolicyChild other)
    {
        state.RejectedIntervals.ShouldHaveSingleItem().Reason.ShouldBe("notMapped");
        state.Accounts.ShouldHaveSingleItem().Sid.ShouldBe(OtherSid);
        await AssertNothingStored(own);
        await AssertNothingStored(other);
    }

    private async Task<PolicyChild> AddSibling(PolicyChild child)
    {
        var sibling = await FamilyApi.CreateChild(_host, child.Owner, child.FamilyId);
        return child with { ChildId = sibling.Id };
    }

    private async Task SavePolicy(SyncPc pc, int shared, int device)
    {
        var (owner, _, childId) = pc.Child;
        await PolicyApi.Save(_host, owner, childId, PolicyApi.Body(shared, (pc.Account.DeviceId, device)));
    }

    private async Task<DeviceResponse[]> ListDevices(PolicyChild child)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, AccountApi.DevicesPath(child.FamilyId));
        using var response = await _host.Send(request, child.Owner.Token);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await FamilyApi.Read<DeviceResponse[]>(response);
    }

    private Task<IReadOnlyList<UsageInterval>> Intervals(PolicyChild child) =>
        StoredUsage.Intervals(_host.Factory.Services, child.FamilyId, child.ChildId);

    // Over all days: the usage of a test that runs around midnight belongs to two of them.
    private async Task AssertTotal(PolicyChild child, long expected)
    {
        var days = await StoredUsage.Days(_host.Factory.Services, child.FamilyId, child.ChildId);
        days.Sum(day => day.DurationMilliseconds).ShouldBe(expected);
    }

    private async Task AssertNothingStored(PolicyChild child)
    {
        var intervals = await Intervals(child);
        intervals.ShouldBeEmpty();
        await AssertTotal(child, 0);
    }
}
