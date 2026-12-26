namespace Brushka.Windows.Application.Accounting;

internal interface IUsageToday
{
    Task<UsageTodayResult> Get(string sid, CancellationToken cancellationToken);
}
