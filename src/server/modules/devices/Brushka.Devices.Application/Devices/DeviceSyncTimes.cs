using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Contracts.Devices;
using Brushka.Devices.Domain.Devices;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Devices.Application.Devices;

internal sealed class DeviceSyncTimes : IDeviceSyncTimes
{
    private readonly IRepository<Device> _devices;
    private readonly IModuleCommits _commits;

    public DeviceSyncTimes(IRepository<Device> devices, [FromKeyedServices(DevicesModule.Key)] IModuleCommits commits)
    {
        _devices = devices;
        _commits = commits;
    }

    public Task<RecordSyncTimeResult> Record(
        Guid deviceId,
        DateTimeOffset syncedAt,
        CancellationToken cancellationToken
    ) => CommitAttempts.Run(token => TryRecord(deviceId, syncedAt, token), cancellationToken);

    private async Task<AttemptResult<RecordSyncTimeResult>> TryRecord(
        Guid deviceId,
        DateTimeOffset syncedAt,
        CancellationToken cancellationToken
    )
    {
        var device = await _devices.GetById(deviceId, cancellationToken);
        if (device is null)
            return new AttemptFinished<RecordSyncTimeResult>(new NotFoundError());

        device.RecordSync(syncedAt);
        var commit = await _commits.Commit(cancellationToken);
        if (commit is ConflictError conflict)
            return conflict;

        return new AttemptFinished<RecordSyncTimeResult>(new SyncTimeRecorded());
    }
}
