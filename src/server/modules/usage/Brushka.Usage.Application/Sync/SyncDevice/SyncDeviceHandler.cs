using Brushka.BuildingBlocks.Application.Callers;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Contracts.Accounts;
using Brushka.Devices.Contracts.Devices;
using Brushka.Families.Contracts.Children;
using Brushka.Families.Contracts.Families;
using Brushka.Policies.Contracts.Limits;
using Brushka.Usage.Application.Intervals;
using Brushka.Usage.Application.Sync.Models;
using Brushka.Usage.Domain.Intervals;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Brushka.Usage.Application.Sync.SyncDevice;

public sealed class SyncDeviceHandler : ICommandHandler<SyncDeviceCommand, SyncDeviceResult>
{
    private readonly ICallerContext _caller;
    private readonly IMappedAccounts _accounts;
    private readonly IFamilyTimeZones _timeZones;
    private readonly IChildProfiles _children;
    private readonly IChildLimits _limits;
    private readonly IUsageLock _lock;
    private readonly IUsageRecorder _recorder;
    private readonly IDeviceSyncTimes _syncTimes;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _time;
    private readonly ILogger<SyncDeviceHandler> _logger;

    public SyncDeviceHandler(
        ICallerContext caller,
        IMappedAccounts accounts,
        IFamilyTimeZones timeZones,
        IChildProfiles children,
        IChildLimits limits,
        IUsageLock usageLock,
        IUsageRecorder recorder,
        IDeviceSyncTimes syncTimes,
        [FromKeyedServices(UsageModule.Key)] IUnitOfWork unitOfWork,
        TimeProvider time,
        ILogger<SyncDeviceHandler> logger
    )
    {
        _caller = caller;
        _accounts = accounts;
        _timeZones = timeZones;
        _children = children;
        _limits = limits;
        _lock = usageLock;
        _recorder = recorder;
        _syncTimes = syncTimes;
        _unitOfWork = unitOfWork;
        _time = time;
        _logger = logger;
    }

    public async ValueTask<SyncDeviceResult> Handle(SyncDeviceCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var deviceId = _caller.RequiredDeviceId;
        if (await _accounts.Find(deviceId, cancellationToken) is not MappedAccountsModel mapped)
            return new NotFoundError();
        if (await _timeZones.Find(mapped.FamilyId, cancellationToken) is not { } timeZone)
            return new NotFoundError();

        return await Sync(deviceId, mapped, timeZone, command.Intervals, cancellationToken);
    }

    private async Task<SyncDeviceResult> Sync(
        Guid deviceId,
        MappedAccountsModel mapped,
        string timeZone,
        IReadOnlyList<ReportedInterval> intervals,
        CancellationToken cancellationToken
    )
    {
        // ADR-0010, sync on the server.
        if (intervals.Count > 0)
            await _lock.Acquire(mapped.FamilyId, cancellationToken);

        var device = await WithExistingChildren(deviceId, mapped, cancellationToken);
        var rejected = await Record(device, intervals, timeZone, cancellationToken);
        var children = await ListLimits(device, cancellationToken);
        var serverTime = _time.GetUtcNow();
        if (await SaveUsageThenSyncTime(deviceId, serverTime, cancellationToken) is NotFoundError notFound)
            return notFound;

        return new SyncDeviceModel(serverTime, timeZone, device.Accounts, children, rejected);
    }

    // ADR-0010, last sync time: the order matters.
    private async Task<RecordSyncTimeResult> SaveUsageThenSyncTime(
        Guid deviceId,
        DateTimeOffset serverTime,
        CancellationToken cancellationToken
    )
    {
        await _unitOfWork.SaveChanges(cancellationToken);
        return await _syncTimes.Record(deviceId, serverTime, cancellationToken);
    }

    // The accounts of a removed child stay mapped until Devices has handled the removal.
    private async Task<UsageDevice> WithExistingChildren(
        Guid deviceId,
        MappedAccountsModel mapped,
        CancellationToken cancellationToken
    )
    {
        var childIds = mapped.Accounts.Select(account => account.ChildId).Distinct().ToList();
        var existing = await _children.ListExisting(mapped.FamilyId, childIds, cancellationToken);
        var accounts = mapped.Accounts.Where(account => existing.Contains(account.ChildId));
        return new UsageDevice(mapped.FamilyId, deviceId, [.. accounts.Select(SyncDeviceMapper.ToAccount)]);
    }

    private async Task<IReadOnlyList<RejectedInterval>> Record(
        UsageDevice device,
        IReadOnlyList<ReportedInterval> intervals,
        string timeZone,
        CancellationToken cancellationToken
    )
    {
        if (intervals.Count == 0)
            return [];

        var decision = await _recorder.Record(device, intervals, timeZone, cancellationToken);
        Log(device.DeviceId, decision);
        return decision.Rejected;
    }

    private void Log(Guid deviceId, UsageDecision decision)
    {
        _logger.LogInformation(
            "Device {DeviceId} sent usage: {AcceptedCount} intervals accepted, {RepeatedCount} repeated, {RejectedCount} rejected.",
            deviceId,
            decision.Accepted.Count,
            decision.RepeatedCount,
            decision.Rejected.Count
        );
        foreach (var (reason, count) in decision.Rejected.CountBy(interval => interval.Reason))
        {
            _logger.LogInformation(
                "Device {DeviceId} sent usage: {RejectedCount} intervals rejected as {RejectionReason}.",
                deviceId,
                count,
                reason
            );
        }
    }

    private async Task<IReadOnlyList<ChildLimitsModel>> ListLimits(
        UsageDevice device,
        CancellationToken cancellationToken
    )
    {
        var childIds = device.Accounts.Select(account => account.ChildId).Distinct().ToList();
        var limits = await _limits.List(device.FamilyId, device.DeviceId, childIds, cancellationToken);
        return [.. limits.Select(SyncDeviceMapper.ToModel)];
    }
}
