using Brushka.Shared.Policy.Days;

namespace Brushka.Windows.Application.Time;

internal sealed record DayUnknown;

internal union CurrentDay(FamilyDay, DayUnknown);
