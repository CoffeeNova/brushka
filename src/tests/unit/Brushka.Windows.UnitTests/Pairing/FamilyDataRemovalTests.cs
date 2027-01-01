using Brushka.Windows.Application.Accounting;
using Brushka.Windows.Application.Data;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Domain.Accounting;
using Brushka.Windows.Domain.Time;

namespace Brushka.Windows.UnitTests.Pairing;

public sealed class FamilyDataRemovalTests
{
    [Test]
    public async Task Remove_Succeeds_WhenNothingIsStored()
    {
        // Arrange
        var token = TestContext.CurrentContext.CancellationToken;
        var accounts = Substitute.For<IRepository<ControlledAccount>>();
        var intervals = Substitute.For<IRepository<UsageInterval>>();
        var states = Substitute.For<IRepository<ClockState>>();
        accounts.List(default!, default).ReturnsForAnyArgs([]);
        intervals.List(default!, default).ReturnsForAnyArgs([]);
        states.GetById(default, default).ReturnsForAnyArgs((ClockState?)null);

        // Act
        await new FamilyDataRemoval(accounts, intervals, states).Remove(token);

        // Assert
        accounts.DidNotReceiveWithAnyArgs().Remove(default!);
        intervals.DidNotReceiveWithAnyArgs().Remove(default!);
        await intervals.Received(1).List(Arg.Any<AllUsageIntervals>(), token);
    }
}
