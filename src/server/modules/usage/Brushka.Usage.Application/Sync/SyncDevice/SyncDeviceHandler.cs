using Brushka.BuildingBlocks.Application.Callers;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Contracts.Accounts;
using Brushka.Families.Contracts.Children;
using Brushka.Families.Contracts.Families;
using Brushka.Policies.Contracts.Limits;
using Brushka.Usage.Application.Intervals;
using Brushka.Usage.Application.Sync.Models;
using Brushka.Usage.Domain.Intervals;
using Mediator;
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
    private readonly TimeProvider _clock;
    private readonly ILogger<SyncDeviceHandler> _logger;

    public SyncDeviceHandler(
        ICallerContext caller,
        IMappedAccounts accounts,
        IFamilyTimeZones timeZones,
        IChildProfiles children,
        IChildLimits limits,
        IUsageLock usageLock,
        IUsageRecorder recorder,
        TimeProvider clock,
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
        _clock = clock;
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

        // Before the children are checked: a removal that commits later deletes this usage after waiting for the lock.
        if (command.Intervals.Count > 0)
            await _lock.Acquire(mapped.FamilyId, cancellationToken);

        var device = await WithExistingChildren(deviceId, mapped, cancellationToken);
        var rejected = await Record(device, command.Intervals, timeZone, cancellationToken);
        var children = await ListLimits(device, cancellationToken);
        return new SyncDeviceModel(_clock.GetUtcNow(), timeZone, device.Accounts, children, rejected);
    }

    // The accounts of a removed child stay mapped until Devices has handled the removal.
    private async Task<UsageDevice> WithExistingChildren(
        Guid deviceId,
        MappedAccountsModel mapped,
        CancellationToken cancellationToken
    )
    {
        var existing = new HashSet<Guid>();
        foreach (var childId in mapped.Accounts.Select(account => account.ChildId).Distinct())
        {
            if (await _children.Exists(mapped.FamilyId, childId, cancellationToken))
                existing.Add(childId);
        }

        var accounts = mapped.Accounts.Where(account => existing.Contains(account.ChildId)).Select(ToUsageAccount);
        return new UsageDevice(mapped.FamilyId, deviceId, [.. accounts]);
    }

    private static UsageAccount ToUsageAccount(MappedAccount account) =>
        new(account.AccountId, account.Sid, account.ChildId, account.MappedSince);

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
        return
        [
            .. limits.Select(child => new ChildLimitsModel(
                child.ChildId,
                child.PolicyVersion,
                child.Device,
                child.Shared
            )),
        ];
    }
}
