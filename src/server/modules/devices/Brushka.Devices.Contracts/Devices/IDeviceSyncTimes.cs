using Brushka.BuildingBlocks.Contracts.Errors;

namespace Brushka.Devices.Contracts.Devices;

public interface IDeviceSyncTimes
{
    Task<RecordSyncTimeResult> Record(Guid deviceId, DateTimeOffset syncedAt, CancellationToken cancellationToken);
}

public sealed record SyncTimeRecorded;

public union RecordSyncTimeResult(SyncTimeRecorded, NotFoundError);
