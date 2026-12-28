using Ardalis.Specification;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.Policies.Application.Limits;
using Brushka.Policies.Contracts.Limits;
using Brushka.Policies.Domain.Limits;
using Brushka.Shared.Contracts.Policies;
using static Brushka.Policies.UnitTests.Limits.TestLimits;

namespace Brushka.Policies.UnitTests.Limits;

public sealed class ChildLimitsReaderTests
{
    private static readonly WeekdayLimits _unlimited = new(null, null, null, null, null, null, null);
    private readonly Guid _familyId = Guid.NewGuid();
    private readonly Guid _childId = Guid.NewGuid();
    private readonly Guid _deviceId = Guid.NewGuid();
    private IReadRepository<ChildPolicy> _policies = null!;
    private ChildLimitsReader _reader = null!;

    [SetUp]
    public void SetUp()
    {
        _policies = Substitute.For<IReadRepository<ChildPolicy>>();
        Store();
        _reader = new ChildLimitsReader(_policies);
    }

    [Test]
    public async Task List_ReturnsUnlimitedVersionZero_WhenChildHasNoPolicy()
    {
        // Act
        var limits = await List(_childId);

        // Assert
        limits.ShouldBe([new ChildLimits(_childId, 0, _unlimited, _unlimited)]);
    }

    [Test]
    public async Task List_ReturnsLimitsOfDevice_WhenPolicyHasSeveralDevices()
    {
        // Arrange
        Store(Policy(_childId, 90, new(Guid.NewGuid(), EveryDay(30)), new(_deviceId, EveryDay(60))));

        // Act
        var limits = await List(_childId);

        // Assert
        limits.ShouldBe([new ChildLimits(_childId, 1, Weekdays(60), Weekdays(90))]);
    }

    [Test]
    public async Task List_ReturnsUnlimitedDevice_WhenPolicyDoesNotNameDevice()
    {
        // Arrange
        Store(Policy(_childId, 90, new DeviceLimits(Guid.NewGuid(), EveryDay(30))));

        // Act
        var limits = await List(_childId);

        // Assert
        limits.ShouldBe([new ChildLimits(_childId, 1, _unlimited, Weekdays(90))]);
    }

    [Test]
    public async Task List_KeepsOrder_WhenSeveralChildrenAreGiven()
    {
        // Arrange
        var siblingId = Guid.NewGuid();
        var withoutPolicyId = Guid.NewGuid();
        Store(Policy(siblingId, 30), Policy(_childId, 90));

        // Act
        var limits = await List(_childId, withoutPolicyId, siblingId);

        // Assert
        limits.Select(child => child.ChildId).ShouldBe([_childId, withoutPolicyId, siblingId]);
        limits.Select(child => child.Shared).ShouldBe([Weekdays(90), _unlimited, Weekdays(30)]);
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private static WeekdayLimits Weekdays(int minutes) =>
        new(minutes, minutes, minutes, minutes, minutes, minutes, minutes);

    private ChildPolicy Policy(Guid childId, int shared, params DeviceLimits[] devices)
    {
        var policy = ChildPolicy.Create(_familyId, childId);
        policy.Replace(EveryDay(shared), devices, Guid.NewGuid(), DateTimeOffset.UtcNow);
        return policy;
    }

    private void Store(params ChildPolicy[] policies) =>
        _policies.List(Arg.Any<ISpecification<ChildPolicy>>(), Cancellation).Returns(policies);

    private Task<IReadOnlyList<ChildLimits>> List(params Guid[] childIds) =>
        _reader.List(_familyId, _deviceId, childIds, Cancellation);
}
