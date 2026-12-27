using Brushka.Shared.Contracts.Policies;

namespace Brushka.Policies.Contracts.Limits;

/// <summary>Device holds the limits of one PC, Shared the limits across all PCs of the child.</summary>
public sealed record ChildLimits(Guid ChildId, int PolicyVersion, WeekdayLimits Device, WeekdayLimits Shared);
