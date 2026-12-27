using Ardalis.Specification;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Domain;
using Brushka.Host.IntegrationTests.Families;
using Brushka.Usage.Application;
using Brushka.Usage.Application.Intervals;
using Brushka.Usage.Domain.Days;
using Brushka.Usage.Domain.Intervals;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Host.IntegrationTests.Usage;

internal static class StoredUsage
{
    public static Task<IReadOnlyList<UsageInterval>> Intervals(
        IServiceProvider services,
        Guid familyId,
        Guid childId
    ) => List(services, familyId, new EveryIntervalOfChild(childId));

    public static Task<IReadOnlyList<DailyUsage>> Days(IServiceProvider services, Guid familyId, Guid childId) =>
        List(services, familyId, new EveryDayOfChild(childId));

    // A PC with one account of the child, not stored: the usage tables have no foreign keys to other modules.
    public static UsageDevice Device(Guid familyId, Guid childId) =>
        new(
            familyId,
            Guid.NewGuid(),
            [new UsageAccount(Guid.NewGuid(), "S-1-5-21-1-2-3-1001", childId, MappedSince: null)]
        );

    public static UsageInterval Interval(UsageDevice device, Guid? intervalId = null)
    {
        var account = device.Accounts.ShouldHaveSingleItem();
        var start = DateTimeOffset.UtcNow.AddHours(-1);
        return UsageInterval.Create(
            device,
            account,
            new ReportedInterval(intervalId ?? Guid.NewGuid(), account.Sid, start, 60_000)
        );
    }

    public static DailyUsage Day(UsageInterval interval)
    {
        var day = DailyUsage.Create(interval, DateOnly.FromDateTime(interval.StartedAt.UtcDateTime));
        day.Add(interval.DurationMilliseconds);
        return day;
    }

    public static async Task Save<T>(IServiceProvider services, Guid familyId, params T[] aggregates)
        where T : AggregateRoot
    {
        await using var scope = FamilyScopes.CreateForParent(services, familyId);
        var repository = scope.ServiceProvider.GetRequiredService<IRepository<T>>();
        foreach (var aggregate in aggregates)
            repository.Add(aggregate);

        await scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(UsageModule.Key).SaveChanges(Cancellation);
    }

    // The returned scope holds the lock of the family's usage until it is disposed, as a running sync does.
    public static async Task<AsyncServiceScope> Lock(IServiceProvider services, Guid familyId)
    {
        var scope = FamilyScopes.CreateForParent(services, familyId);
        await scope.ServiceProvider.GetRequiredService<IUsageLock>().Acquire(familyId, Cancellation);
        return scope;
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private static async Task<IReadOnlyList<T>> List<T>(
        IServiceProvider services,
        Guid familyId,
        ISpecification<T> specification
    )
        where T : AggregateRoot
    {
        await using var scope = FamilyScopes.CreateForParent(services, familyId);
        return await scope.ServiceProvider.GetRequiredService<IReadRepository<T>>().List(specification, Cancellation);
    }

    private sealed class EveryIntervalOfChild : Specification<UsageInterval>
    {
        public EveryIntervalOfChild(Guid childId)
        {
            Query.Where(interval => interval.ChildId == childId).OrderBy(interval => interval.StartedAt);
        }
    }

    private sealed class EveryDayOfChild : Specification<DailyUsage>
    {
        public EveryDayOfChild(Guid childId)
        {
            Query.Where(day => day.ChildId == childId).OrderBy(day => day.Date);
        }
    }
}
