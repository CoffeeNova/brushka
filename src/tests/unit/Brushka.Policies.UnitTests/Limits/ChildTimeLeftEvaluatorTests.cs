using Ardalis.Specification;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.Policies.Application.Limits;
using Brushka.Policies.Contracts.Limits;
using Brushka.Policies.Domain.Limits;
using Brushka.Shared.Policy.Limits;
using static Brushka.Policies.UnitTests.Limits.TestLimits;

namespace Brushka.Policies.UnitTests.Limits;

public sealed class ChildTimeLeftEvaluatorTests
{
    private const string TimeZone = "Europe/Berlin";
    private static readonly DateTimeOffset _now = new(2027, 1, 4, 11, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset _nextDay = new(2027, 1, 4, 23, 0, 0, TimeSpan.Zero);
    private readonly Guid _familyId = Guid.NewGuid();
    private readonly Guid _childId = Guid.NewGuid();
    private readonly Guid _laptop = Guid.NewGuid();
    private readonly Guid _desktop = Guid.NewGuid();
    private IReadRepository<ChildPolicy> _policies = null!;
    private ChildTimeLeftEvaluator _evaluator = null!;

    [SetUp]
    public void SetUp()
    {
        _policies = Substitute.For<IReadRepository<ChildPolicy>>();
        Store(null);
        _evaluator = new ChildTimeLeftEvaluator(_policies);
    }

    [Test]
    public async Task Evaluate_CountsAllPcsForSharedLimit_WhenOtherPcWasUsed()
    {
        // Arrange
        Store(Policy(shared: 120, laptop: null));

        // Act
        var result = await Evaluate(Used(_laptop, 5400), Used(_desktop, 0));

        // Assert
        Devices(result).ShouldBe([Left(_laptop, 1800), Left(_desktop, 1800)]);
    }

    [Test]
    public async Task Evaluate_ReturnsSmallerRemainder_WhenBothLimitsApply()
    {
        // Arrange
        Store(Policy(shared: 120, laptop: 60));

        // Act
        var result = await Evaluate(Used(_laptop, 600), Used(_desktop, 0));

        // Assert
        Devices(result).ShouldBe([Left(_laptop, 3000), Left(_desktop, 6600)]);
    }

    [Test]
    public async Task Evaluate_ReturnsZero_WhenLimitIsUsedUp()
    {
        // Arrange
        Store(Policy(shared: null, laptop: 60));

        // Act
        var result = await Evaluate(Used(_laptop, 4000), Used(_desktop, 0));

        // Assert
        Devices(result).ShouldBe([new DeviceTimeLeft(_laptop, 0, false, _nextDay), Left(_desktop, null)]);
    }

    [Test]
    public async Task Evaluate_ReturnsNull_WhenChildHasNoPolicy()
    {
        // Act
        var result = await Evaluate(Used(_laptop, 600), Used(_desktop, 0));

        // Assert
        Devices(result).ShouldBe([Left(_laptop, null), Left(_desktop, null)]);
    }

    [Test]
    public async Task Evaluate_EqualsEngine_WhenInputIsSame()
    {
        // Arrange
        var policy = Policy(shared: 120, laptop: 60);
        Store(policy);

        // Act
        var result = await Evaluate(Used(_laptop, 600), Used(_desktop, 1200));

        // Assert
        Devices(result).ShouldBe([FromEngine(policy, _laptop), FromEngine(policy, _desktop)]);
    }

    [Test]
    public async Task Evaluate_KeepsOrder_WhenSeveralPcsAreGiven()
    {
        // Act
        var result = await Evaluate(Used(_desktop, 0), Used(_laptop, 0));

        // Assert
        Devices(result).Select(device => device.DeviceId).ShouldBe([_desktop, _laptop]);
    }

    [Test]
    public async Task Evaluate_ReturnsError_WhenTimeZoneIsUnknown()
    {
        // Arrange
        var usage = new ChildUsage(_familyId, _childId, _now, "Mars/Base", [Used(_laptop, 0)]);

        // Act
        var result = await _evaluator.Evaluate(usage, Cancellation);

        // Assert
        result.Value.ShouldBeOfType<UnknownFamilyTimeZoneError>();
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private static DeviceUsedSeconds Used(Guid deviceId, long seconds) => new(deviceId, seconds);

    private static DeviceTimeLeft Left(Guid deviceId, long? seconds) => new(deviceId, seconds, true, _nextDay);

    private static IReadOnlyList<DeviceTimeLeft> Devices(ChildTimeLeftResult result) =>
        result.Value.ShouldBeOfType<ChildTimeLeft>().Devices;

    private static DailyLimits Limits(int? minutes) => minutes is { } limit ? EveryDay(limit) : DailyLimits.Unlimited;

    private DeviceTimeLeft FromEngine(ChildPolicy policy, Guid deviceId)
    {
        var input = new DailyLimitInput
        {
            Policy = new DailyLimitPolicy(policy.For(deviceId), policy.Shared),
            DeviceId = deviceId,
            Usage = [new DeviceUsage(_laptop, 600), new DeviceUsage(_desktop, 1200)],
            Grants = [],
            Now = _now,
            TimeZoneId = TimeZone,
        };
        var expected = DailyLimitEngine.Evaluate(input).Value.ShouldBeOfType<DailyLimitEvaluation>();
        return new DeviceTimeLeft(deviceId, expected.SecondsLeft, expected.AllowedNow, expected.NextDayStart);
    }

    private ChildPolicy Policy(int? shared, int? laptop)
    {
        var policy = ChildPolicy.Create(_familyId, _childId);
        policy.Replace(Limits(shared), [new DeviceLimits(_laptop, Limits(laptop))], Guid.NewGuid(), _now);
        return policy;
    }

    private void Store(ChildPolicy? policy) =>
        _policies.FirstOrDefault(Arg.Any<ISpecification<ChildPolicy>>(), Cancellation).Returns(policy);

    private Task<ChildTimeLeftResult> Evaluate(params DeviceUsedSeconds[] devices) =>
        _evaluator.Evaluate(new ChildUsage(_familyId, _childId, _now, TimeZone, devices), Cancellation);
}
