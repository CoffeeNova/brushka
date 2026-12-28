using Brushka.BuildingBlocks.Application.Data;
using Brushka.Policies.Contracts.Limits;
using Brushka.Policies.Domain.Limits;
using Brushka.Shared.Policy.Limits;

namespace Brushka.Policies.Application.Limits;

internal sealed class ChildTimeLeftEvaluator : IChildTimeLeft
{
    private readonly IReadRepository<ChildPolicy> _policies;

    public ChildTimeLeftEvaluator(IReadRepository<ChildPolicy> policies)
    {
        _policies = policies;
    }

    public async Task<ChildTimeLeftResult> Evaluate(ChildUsage usage, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(usage);
        var stored = await _policies.FirstOrDefault(
            new PolicyOfChild(usage.FamilyId, usage.ChildId),
            cancellationToken
        );
        var policy = stored ?? ChildPolicy.Create(usage.FamilyId, usage.ChildId);
        List<DeviceTimeLeft> devices = [with(capacity: usage.Devices.Count)];
        foreach (var (deviceId, _) in usage.Devices)
        {
            if (DailyLimitEngine.Evaluate(Input(usage, policy, deviceId)) is not DailyLimitEvaluation evaluation)
                return new UnknownFamilyTimeZoneError();

            devices.Add(ToTimeLeft(deviceId, evaluation));
        }

        return new ChildTimeLeft(devices);
    }

    private static DailyLimitInput Input(ChildUsage usage, ChildPolicy policy, Guid deviceId) =>
        new()
        {
            Policy = new DailyLimitPolicy(policy.For(deviceId), policy.Shared),
            DeviceId = deviceId,
            Usage = [.. usage.Devices.Select(device => new DeviceUsage(device.DeviceId, device.Seconds))],
            Grants = [],
            Now = usage.Now,
            TimeZoneId = usage.TimeZoneId,
        };

    private static DeviceTimeLeft ToTimeLeft(Guid deviceId, DailyLimitEvaluation evaluation) =>
        new(deviceId, evaluation.SecondsLeft, evaluation.AllowedNow, evaluation.NextDayStart);
}
