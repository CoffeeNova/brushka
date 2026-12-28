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

namespace Brushka.Usage.Application.Status.GetChildStatus;

public sealed class GetChildStatusHandler : IQueryHandler<GetChildStatusQuery, GetChildStatusResult>
{
    private readonly IChildProfiles _children;
    private readonly IFamilyTimeZones _timeZones;
    private readonly IMappedAccounts _accounts;
    private readonly IReadRepository<UsageInterval> _intervals;
    private readonly IChildTimeLeft _timeLeft;
    private readonly TimeProvider _clock;
    private readonly ILogger<GetChildStatusHandler> _logger;

    public GetChildStatusHandler(
        IChildProfiles children,
        IFamilyTimeZones timeZones,
        IMappedAccounts accounts,
        IReadRepository<UsageInterval> intervals,
        IChildTimeLeft timeLeft,
        TimeProvider clock,
        ILogger<GetChildStatusHandler> logger
    )
    {
        _children = children;
        _timeZones = timeZones;
        _accounts = accounts;
        _intervals = intervals;
        _timeLeft = timeLeft;
        _clock = clock;
        _logger = logger;
    }

    public async ValueTask<GetChildStatusResult> Handle(GetChildStatusQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (await _children.FindFamily(query.ChildId, cancellationToken) is not { } familyId)
            return new NotFoundError();
        if (await _timeZones.Find(familyId, cancellationToken) is not { } timeZone)
            return new NotFoundError();

        var now = _clock.GetUtcNow();
        if (FamilyCalendar.Day(now, timeZone) is not FamilyDay day)
            return UnknownDay(familyId);

        var used = await SumUsage(familyId, query.ChildId, day, cancellationToken);
        var usage = new ChildUsage(familyId, query.ChildId, now, timeZone, [.. used.Select(ChildStatusMapper.ToUsed)]);
        var result = await _timeLeft.Evaluate(usage, cancellationToken);
        return result switch
        {
            ChildTimeLeft left => ToModel(day.Date, used, left),
            UnknownFamilyTimeZoneError => UnknownDay(familyId),
            null => throw new UnreachableException(),
        };
    }

    private static ChildStatusModel ToModel(DateOnly date, IReadOnlyList<DeviceSeconds> used, ChildTimeLeft left) =>
        new(
            date,
            used.Sum(device => device.Seconds),
            [.. left.Devices.Zip(used, (device, usage) => ChildStatusMapper.ToModel(device, usage.Seconds))]
        );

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

    private FamilyDayUnknownError UnknownDay(Guid familyId)
    {
        _logger.LogError("Family {FamilyId} has an unknown time zone: no child status.", familyId);
        return new FamilyDayUnknownError();
    }
}
