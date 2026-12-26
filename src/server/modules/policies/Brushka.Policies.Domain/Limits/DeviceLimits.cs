using Brushka.Shared.Policy.Limits;

namespace Brushka.Policies.Domain.Limits;

public sealed record DeviceLimits(Guid DeviceId, DailyLimits Limits);
