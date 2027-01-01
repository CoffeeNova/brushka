using Brushka.Windows.Application.Accounting;
using Brushka.Windows.Application.Data;
using Brushka.Windows.Domain.Accounting;
using Brushka.Windows.Domain.Time;

namespace Brushka.Windows.Application.Pairing;

internal sealed class FamilyDataRemoval : IFamilyDataRemoval
{
    private readonly IRepository<ControlledAccount> _accounts;
    private readonly IRepository<UsageInterval> _intervals;
    private readonly IRepository<ClockState> _clockStates;

    public FamilyDataRemoval(
        IRepository<ControlledAccount> accounts,
        IRepository<UsageInterval> intervals,
        IRepository<ClockState> clockStates
    )
    {
        _accounts = accounts;
        _intervals = intervals;
        _clockStates = clockStates;
    }

    public async Task Remove(CancellationToken cancellationToken)
    {
        foreach (var account in await _accounts.List(new ControlledAccounts(), cancellationToken))
            _accounts.Remove(account);

        foreach (var interval in await _intervals.List(new AllUsageIntervals(), cancellationToken))
            _intervals.Remove(interval);

        // The last known time is no family data: without it, a PC clock that was set back would be trusted.
        var clockState = await _clockStates.GetById(ClockState.SingleId, cancellationToken);
        clockState?.ForgetTimeZone();
    }
}
