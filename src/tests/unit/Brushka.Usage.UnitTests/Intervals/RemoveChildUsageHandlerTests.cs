using Ardalis.Specification;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.Families.Contracts.Children;
using Brushka.Usage.Application.Intervals;
using Brushka.Usage.Application.Intervals.RemoveChildUsage;
using Brushka.Usage.Domain.Days;
using Brushka.Usage.Domain.Intervals;
using Microsoft.Extensions.Logging.Abstractions;

namespace Brushka.Usage.UnitTests.Intervals;

public sealed class RemoveChildUsageHandlerTests
{
    [Test]
    public async Task Handle_TakesLockBeforeReadingUsage_WhenChildIsRemoved()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var removed = new ChildProfileRemoved(Guid.NewGuid(), Guid.NewGuid());
        var interval = TestIntervals.Create(DateTimeOffset.UnixEpoch, 1000);
        var day = DailyUsage.Create(interval, DateOnly.FromDateTime(DateTime.UnixEpoch));
        var usageLock = Substitute.For<IUsageLock>();
        var intervals = Substitute.For<IRepository<UsageInterval>>();
        intervals.List(Arg.Any<ISpecification<UsageInterval>>(), cancellationToken).Returns([interval]);
        var days = Substitute.For<IRepository<DailyUsage>>();
        days.List(Arg.Any<ISpecification<DailyUsage>>(), cancellationToken).Returns([day]);
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var logger = NullLogger<RemoveChildUsageHandler>.Instance;
        var handler = new RemoveChildUsageHandler(usageLock, intervals, days, unitOfWork, logger);

        // Act
        await handler.Handle(removed, cancellationToken);

        // Assert: usage committed between a read and the lock would stay behind.
        Received.InOrder(() =>
        {
            usageLock.Acquire(removed.FamilyId, cancellationToken);
            intervals.List(Arg.Any<ISpecification<UsageInterval>>(), cancellationToken);
            days.List(Arg.Any<ISpecification<DailyUsage>>(), cancellationToken);
            intervals.Remove(interval);
            days.Remove(day);
            unitOfWork.SaveChanges(cancellationToken);
        });
    }
}
