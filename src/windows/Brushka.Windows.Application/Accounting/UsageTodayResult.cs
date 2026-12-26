using Brushka.Shared.Policy.Days;
using Brushka.Windows.Application.Time;

namespace Brushka.Windows.Application.Accounting;

internal sealed record DayUsage(FamilyDay Day, TimeSpan Counted, bool IsVerified);

internal union UsageTodayResult(DayUsage, DayUnknown);
