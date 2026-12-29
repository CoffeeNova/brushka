using System.Diagnostics;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Contracts.Accounts;
using Brushka.Families.Contracts.Children;
using Brushka.Families.Contracts.Families;
using Brushka.Policies.Contracts.Limits;
using Brushka.Shared.Policy.Days;
using Brushka.Usage.Application.Status.Models;
using Brushka.Usage.Domain.Days;
using Brushka.Usage.Domain.Intervals;
using Mediator;
using Microsoft.Extensions.Logging;
using PoliciesTimeZoneError = Brushka.Policies.Contracts.Limits.UnknownFamilyTimeZoneError;

namespace Brushka.Usage.Application.Status.GetChildStatus;

public sealed class GetChildStatusHandler : IQueryHandler<GetChildStatusQuery, GetChildStatusResult>
{
    private readonly IChildProfiles _children;
    private readonly IFamilyTimeZones _timeZones;
    private readonly IMappedAccounts _accounts;
    private readonly IReadRepository<UsageInterval> _intervals;
    private readonly IChildTimeLeft _timeLeft;
    private readonly TimeProvider _time;
    private readonly ILogger<GetChildStatusHandler> _logger;

    public GetChildStatusHandler(
        IChildProfiles children,
        IFamilyTimeZones timeZones,
        IMappedAccounts accounts,
        IReadRepository<UsageInterval> intervals,
        IChildTimeLeft timeLeft,
        TimeProvider time,
        ILogger<GetChildStatusHandler> logger
    )
    {
        _children = children;
        _timeZones = timeZones;
        _accounts = accounts;
        _intervals = intervals;
        _timeLeft = timeLeft;
        _time = time;
        _logger = logger;
    }

    public async ValueTask<GetChildStatusResult> Handle(GetChildStatusQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (await _children.FindFamily(query.ChildId, cancellationToken) is not { } familyId)
            return new NotFoundError();
        if (await _timeZones.Find(familyId, cancellationToken) is not { } timeZone)
            return new NotFoundError();

        var now = _time.GetUtcNow();
        if (FamilyCalendar.Day(now, timeZone) is not FamilyDay day)
            return ReportUnknownTimeZone(familyId);

        var used = await SumUsage(familyId, query.ChildId, day, cancellationToken);
        var usage = new ChildUsage(familyId, query.ChildId, now, timeZone, [.. used.Select(ChildStatusMapper.ToUsed)]);
        return await Evaluate(usage, day.Date, used, cancellationToken);
    }

    private static ChildStatusModel ToModel(DateOnly date, IReadOnlyList<DeviceSeconds> used, ChildTimeLeft left)
    {
        var timeLeft = left.Devices.ToDictionary(device => device.DeviceId);
        return new(
            date,
            used.Sum(device => device.Seconds),
            [.. used.Select(device => ChildStatusMapper.ToModel(timeLeft[device.DeviceId], device.Seconds))]
        );
    }

    private async Task<GetChildStatusResult> Evaluate(
        ChildUsage usage,
        DateOnly date,
        IReadOnlyList<DeviceSeconds> used,
        CancellationToken cancellationToken
    )
    {
        var result = await _timeLeft.Evaluate(usage, cancellationToken);
        return result switch
        {
            ChildTimeLeft left => ToModel(date, used, left),
            PoliciesTimeZoneError => ReportUnknownTimeZone(usage.FamilyId),
            null => throw new UnreachableException(),
        };
    }

    private async Task<IReadOnlyList<DeviceSeconds>> SumUsage(
        Guid familyId,
        Guid childId,
        FamilyDay day,
        CancellationToken cancellationToken
    )
    {
        var accounts = await _accounts.ListOfChild(familyId, childId, cancellationToken);
        var spans = await _intervals.List(new UsageOfChildOnDay(familyId, childId, day), cancellationToken);
        return DeviceDayUsage.Of([.. accounts.Select(ChildStatusMapper.ToCounted)], spans, day);
    }

    private UnknownFamilyTimeZoneError ReportUnknownTimeZone(Guid familyId)
    {
        _logger.LogError("Family {FamilyId} has an unknown time zone: no child status.", familyId);
        return new UnknownFamilyTimeZoneError();
    }
}
