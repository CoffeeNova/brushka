using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Contracts.Devices;
using Brushka.Devices.Domain.Devices;
using Brushka.Host.IntegrationTests.Families;
using Brushka.Host.IntegrationTests.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Host.IntegrationTests.Devices;

public sealed class DeviceSyncTimesTests
{
    private static readonly DateTimeOffset _syncedAt = new(2027, 1, 4, 12, 0, 0, TimeSpan.Zero);
    private BrushkaFactory? _factory;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        var database = await MigratedDatabase.Create();
        _factory = new BrushkaFactory(database.ConnectionString);
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        if (_factory is not null)
            await _factory.DisposeAsync();
    }

    [Test]
    public async Task Record_ReturnsNotFound_WhenDeviceIsOfOtherFamily()
    {
        // Arrange
        var device = await RegisteredDevices.CreateAndSave(Services, Guid.NewGuid());
        await using var scope = FamilyScopes.CreateForParent(Services, Guid.NewGuid());

        // Act
        var result = await Record(scope, device.Id, _syncedAt);

        // Assert
        result.Value.ShouldBeOfType<NotFoundError>();
        var stored = await ReadSyncTime(device);
        stored.ShouldBeNull();
    }

    [Test]
    public async Task Record_KeepsLaterTime_WhenSyncsOverlap()
    {
        // Arrange
        var device = await RegisteredDevices.CreateAndSave(Services, Guid.NewGuid());
        await using var earlier = FamilyScopes.CreateForParent(Services, device.FamilyId);
        await using var later = FamilyScopes.CreateForParent(Services, device.FamilyId);
        await RegisteredDevices.Load(earlier, device.Id);
        await Record(later, device.Id, _syncedAt);

        // Act
        var result = await Record(earlier, device.Id, _syncedAt.AddSeconds(-1));

        // Assert
        result.Value.ShouldBeOfType<SyncTimeRecorded>();
        var stored = await ReadSyncTime(device);
        stored.ShouldBe(_syncedAt);
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private IServiceProvider Services => _factory.ShouldNotBeNull().Services;

    private static Task<RecordSyncTimeResult> Record(AsyncServiceScope scope, Guid deviceId, DateTimeOffset syncedAt) =>
        scope.ServiceProvider.GetRequiredService<IDeviceSyncTimes>().Record(deviceId, syncedAt, Cancellation);

    private async Task<DateTimeOffset?> ReadSyncTime(Device device)
    {
        await using var scope = FamilyScopes.CreateForParent(Services, device.FamilyId);
        var stored = await RegisteredDevices.Load(scope, device.Id);
        return stored.LastSyncAt;
    }
}
