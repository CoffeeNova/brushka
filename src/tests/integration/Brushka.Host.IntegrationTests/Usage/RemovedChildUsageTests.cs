using System.Net;
using Brushka.Host.IntegrationTests.Families;
using Brushka.Host.IntegrationTests.Identity.Devices;
using Brushka.Host.IntegrationTests.Migrations;
using Brushka.Host.IntegrationTests.Policies;
using Brushka.Shared.Contracts.Sync;
using Brushka.Usage.Domain.Days;
using Brushka.Usage.Domain.Intervals;

namespace Brushka.Host.IntegrationTests.Usage;

public sealed class RemovedChildUsageTests
{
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
    public async Task DeleteChild_RemovesOnlyItsUsage_WhenTwoChildrenShareOnePc()
    {
        // Arrange
        var child = await PolicyApi.CreateChild(_host);
        var siblingId = await StoreUsageOnOnePc(child);

        // Act
        using var response = await FamilyApi.DeleteChild(_host, child.Owner, child.FamilyId, child.ChildId);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var removed = await Stored(child.FamilyId, child.ChildId);
        var sibling = await Stored(child.FamilyId, siblingId);
        removed.Intervals.ShouldBeEmpty();
        removed.Days.ShouldBeEmpty();
        sibling.Intervals.ShouldHaveSingleItem();
        sibling.Days.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Run_ChangesNothing_WhenEventIsDeliveredTwice()
    {
        // Arrange
        var child = await PolicyApi.CreateChild(_host);
        var siblingId = await StoreUsageOnOnePc(child);
        using var response = await FamilyApi.DeleteChild(_host, child.Owner, child.FamilyId, child.ChildId);
        var occurredAt = DateTimeOffset.UtcNow.AddMinutes(-10);
        await StoredOutbox.Add(ConnectionString, child.FamilyId, child.ChildId, occurredAt);

        // Act
        await CleanupJobs.Run(_host.Factory.Services, "families-outbox");

        // Assert
        var undelivered = await StoredOutbox.Count(ConnectionString, "families", child.FamilyId);
        undelivered.ShouldBe(0);
        var sibling = await Stored(child.FamilyId, siblingId);
        sibling.Intervals.ShouldHaveSingleItem();
        sibling.Days.ShouldHaveSingleItem();
    }

    [Test]
    public async Task DeleteChild_LeavesNoUsage_WhenSyncWaitsForLock()
    {
        // Arrange
        var child = await PolicyApi.CreateChild(_host);
        var pc = await SyncApi.CreatePc(_host, child);

        // Act
        var state = await SyncDuringRemoval(pc);

        // Assert
        state.RejectedIntervals.ShouldHaveSingleItem().Reason.ShouldBe("notMapped");
        state.Accounts.ShouldBeEmpty();
        var stored = await Stored(child.FamilyId, child.ChildId);
        stored.Intervals.ShouldBeEmpty();
        stored.Days.ShouldBeEmpty();
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private string ConnectionString => _host.Database.ConnectionString;

    // The sync has read the mapping and waits for the lock when the child is removed.
    private async Task<SyncResponse> SyncDuringRemoval(SyncPc pc)
    {
        var (owner, familyId, childId) = pc.Child;
        var holder = await StoredUsage.Lock(_host.Factory.Services, familyId);
        var sync = SyncApi.Sync(_host, pc.Token, SyncApi.Interval());
        await DatabaseInspector.WaitUntilBlocked(ConnectionString, 1, Cancellation);
        var removal = FamilyApi.DeleteChild(_host, owner, familyId, childId);
        await DatabaseInspector.WaitUntilBlocked(ConnectionString, 2, Cancellation);
        await holder.DisposeAsync();
        using var response = await removal;
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        return await sync;
    }

    // One interval and one day for the child and for a new sibling, on the same PC. Returns the sibling.
    private async Task<Guid> StoreUsageOnOnePc(PolicyChild child)
    {
        var sibling = await FamilyApi.CreateChild(_host, child.Owner, child.FamilyId);
        var deviceId = Guid.NewGuid();
        foreach (var childId in new[] { child.ChildId, sibling.Id })
        {
            var device = StoredUsage.Device(child.FamilyId, childId) with { DeviceId = deviceId };
            var interval = StoredUsage.Interval(device);
            await StoredUsage.Save(_host.Factory.Services, child.FamilyId, interval);
            await StoredUsage.Save(_host.Factory.Services, child.FamilyId, StoredUsage.Day(interval));
        }

        return sibling.Id;
    }

    private async Task<(IReadOnlyList<UsageInterval> Intervals, IReadOnlyList<DailyUsage> Days)> Stored(
        Guid familyId,
        Guid childId
    )
    {
        var intervals = await StoredUsage.Intervals(_host.Factory.Services, familyId, childId);
        var days = await StoredUsage.Days(_host.Factory.Services, familyId, childId);
        return (intervals, days);
    }
}
