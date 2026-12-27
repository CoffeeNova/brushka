using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Application.Events;
using Brushka.Families.Contracts.Children;
using Brushka.Usage.Domain.Days;
using Brushka.Usage.Domain.Intervals;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Brushka.Usage.Application.Intervals.RemoveChildUsage;

internal sealed class RemoveChildUsageHandler : IIntegrationEventHandler<ChildProfileRemoved>
{
    private readonly IUsageLock _lock;
    private readonly IRepository<UsageInterval> _intervals;
    private readonly IRepository<DailyUsage> _days;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<RemoveChildUsageHandler> _logger;

    public RemoveChildUsageHandler(
        IUsageLock usageLock,
        IRepository<UsageInterval> intervals,
        IRepository<DailyUsage> days,
        [FromKeyedServices(UsageModule.Key)] IUnitOfWork unitOfWork,
        ILogger<RemoveChildUsageHandler> logger
    )
    {
        _lock = usageLock;
        _intervals = intervals;
        _days = days;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Handle(ChildProfileRemoved integrationEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);
        var (familyId, childId) = integrationEvent;
        // Before the read: a running sync may still add usage of the child.
        await _lock.Acquire(familyId, cancellationToken);
        var intervals = await _intervals.List(new IntervalsOfChild(familyId, childId), cancellationToken);
        var days = await _days.List(new DaysOfChild(familyId, childId), cancellationToken);
        foreach (var interval in intervals)
            _intervals.Remove(interval);
        foreach (var day in days)
            _days.Remove(day);

        await _unitOfWork.SaveChanges(cancellationToken);
        _logger.LogInformation(
            "Deleted {IntervalCount} usage intervals of removed child {ChildId}.",
            intervals.Count,
            childId
        );
    }
}
