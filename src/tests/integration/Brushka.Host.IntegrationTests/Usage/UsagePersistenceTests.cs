using Brushka.Host.IntegrationTests.Migrations;
using Microsoft.EntityFrameworkCore;

namespace Brushka.Host.IntegrationTests.Usage;

public sealed class UsagePersistenceTests
{
    private BrushkaFactory? _factory;
    private Guid _familyId;
    private Guid _childId;

    [OneTimeSetUp]
    public async Task CreateHost()
    {
        var database = await MigratedDatabase.Create();
        _factory = new BrushkaFactory(database.ConnectionString);
    }

    [OneTimeTearDown]
    public async Task DisposeHost()
    {
        if (_factory is not null)
            await _factory.DisposeAsync();
    }

    [SetUp]
    public void SetUp()
    {
        _familyId = Guid.NewGuid();
        _childId = Guid.NewGuid();
    }

    [Test]
    public async Task SaveChanges_Throws_WhenDeviceRepeatsIntervalId()
    {
        // Arrange
        var device = StoredUsage.Device(_familyId, _childId);
        var first = StoredUsage.Interval(device);
        var second = StoredUsage.Interval(device, first.IntervalId);
        await StoredUsage.Save(Services, _familyId, first);

        // Act and Assert
        await Should.ThrowAsync<DbUpdateException>(() => StoredUsage.Save(Services, _familyId, second));
    }

    [Test]
    public async Task SaveChanges_StoresBoth_WhenDevicesUseSameIntervalId()
    {
        // Arrange
        var first = StoredUsage.Interval(StoredUsage.Device(_familyId, _childId));
        var second = StoredUsage.Interval(StoredUsage.Device(_familyId, _childId), first.IntervalId);

        // Act
        await StoredUsage.Save(Services, _familyId, first, second);

        // Assert
        var stored = await StoredUsage.Intervals(Services, _familyId, _childId);
        stored.Select(interval => interval.Id).ShouldBe([first.Id, second.Id], ignoreOrder: true);
    }

    [Test]
    public async Task SaveChanges_Throws_WhenDayOfAccountAndChildRepeats()
    {
        // Arrange
        var interval = StoredUsage.Interval(StoredUsage.Device(_familyId, _childId));
        await StoredUsage.Save(Services, _familyId, StoredUsage.Day(interval));

        // Act and Assert
        await Should.ThrowAsync<DbUpdateException>(() =>
            StoredUsage.Save(Services, _familyId, StoredUsage.Day(interval))
        );
    }

    [Test]
    public async Task List_ReturnsNothing_WhenFamilyIsOutOfScope()
    {
        // Arrange
        var interval = StoredUsage.Interval(StoredUsage.Device(_familyId, _childId));
        await StoredUsage.Save(Services, _familyId, interval);
        await StoredUsage.Save(Services, _familyId, StoredUsage.Day(interval));

        // Act
        var intervals = await StoredUsage.Intervals(Services, Guid.NewGuid(), _childId);
        var days = await StoredUsage.Days(Services, Guid.NewGuid(), _childId);

        // Assert
        intervals.ShouldBeEmpty();
        days.ShouldBeEmpty();
        var own = await StoredUsage.Intervals(Services, _familyId, _childId);
        own.ShouldHaveSingleItem();
    }

    private IServiceProvider Services => _factory.ShouldNotBeNull().Services;
}
