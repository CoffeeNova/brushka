using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Devices;
using Brushka.Devices.Contracts.Devices;
using Brushka.Devices.Domain.Devices;

namespace Brushka.Devices.UnitTests.Devices;

public sealed class DeviceSyncTimesTests
{
    private static readonly DateTimeOffset _syncedAt = new(2027, 1, 4, 12, 0, 0, TimeSpan.Zero);
    private IRepository<Device> _devices = null!;
    private IModuleCommits _commits = null!;
    private DeviceSyncTimes _syncTimes = null!;

    [SetUp]
    public void SetUp()
    {
        _devices = Substitute.For<IRepository<Device>>();
        _commits = Substitute.For<IModuleCommits>();
        _commits.Commit(Cancellation).Returns(new ChangesCommitted());
        _syncTimes = new DeviceSyncTimes(_devices, _commits);
    }

    [Test]
    public async Task Record_SavesTime_WhenDeviceExists()
    {
        // Arrange
        var device = StoredDevice();

        // Act
        var result = await _syncTimes.Record(device.Id, _syncedAt, Cancellation);

        // Assert
        result.Value.ShouldBeOfType<SyncTimeRecorded>();
        device.LastSyncAt.ShouldBe(_syncedAt);
        await _commits.Received(1).Commit(Cancellation);
    }

    [Test]
    public async Task Record_ReadsDeviceAgain_WhenCommitConflicts()
    {
        // Arrange
        var device = StoredDevice();
        _commits.Commit(Cancellation).Returns(new ConflictError(), new ChangesCommitted());

        // Act
        var result = await _syncTimes.Record(device.Id, _syncedAt, Cancellation);

        // Assert
        result.Value.ShouldBeOfType<SyncTimeRecorded>();
        await _devices.Received(2).GetById(device.Id, Cancellation);
    }

    [Test]
    public async Task Record_ReturnsNotFound_WhenDeviceIsMissing()
    {
        // Act
        var result = await _syncTimes.Record(Guid.NewGuid(), _syncedAt, Cancellation);

        // Assert
        result.Value.ShouldBeOfType<NotFoundError>();
        _commits.ReceivedCalls().ShouldBeEmpty();
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private Device StoredDevice()
    {
        var device = Device
            .Create(Guid.NewGuid(), Guid.NewGuid(), "PC", DevicePlatform.Windows, "Windows", "1.0")
            .Value.ShouldBeOfType<Device>();
        _devices.GetById(device.Id, Cancellation).Returns(device);
        return device;
    }
}
