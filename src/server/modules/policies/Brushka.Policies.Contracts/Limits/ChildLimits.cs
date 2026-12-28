using Brushka.Shared.Contracts.Policies;

namespace Brushka.Policies.Contracts.Limits;

public sealed record ChildLimits(Guid ChildId, int PolicyVersion, WeekdayLimits Device, WeekdayLimits Shared);
