using Ardalis.Specification;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Contracts.Accounts;
using Brushka.Families.Contracts.Children;
using Brushka.Policies.Application.Limits;
using Brushka.Policies.Application.Limits.GetPolicy;
using Brushka.Policies.Application.Limits.Models;
using Brushka.Policies.Domain.Limits;
using Brushka.Shared.Policy.Limits;
using static Brushka.Policies.UnitTests.Limits.TestLimits;

namespace Brushka.Policies.UnitTests.Limits;

public sealed class GetPolicyHandlerTests
{
    private readonly Guid _familyId = Guid.NewGuid();
    private readonly Guid _childId = Guid.NewGuid();
    private readonly Guid _deviceId = Guid.NewGuid();
    private IChildProfiles _children = null!;
    private IChildDevices _devices = null!;
    private IReadRepository<ChildPolicy> _policies = null!;
    private GetPolicyHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _children = Substitute.For<IChildProfiles>();
        _devices = Substitute.For<IChildDevices>();
        _policies = Substitute.For<IReadRepository<ChildPolicy>>();
        _children.FindFamily(_childId, Cancellation).Returns(_familyId);
        _devices.List(_familyId, _childId, Cancellation).Returns([]);
        _handler = new GetPolicyHandler(_children, _devices, _policies);
    }

    [Test]
    public async Task Handle_ReturnsNotFound_WhenChildIsUnknown()
    {
        // Arrange
        _children.FindFamily(_childId, Cancellation).Returns((Guid?)null);

        // Act
        var result = await Get();

        // Assert
        result.Value.ShouldBeOfType<NotFoundError>();
        _devices.ReceivedCalls().ShouldBeEmpty();
        _policies.ReceivedCalls().ShouldBeEmpty();
    }

    [Test]
    public async Task Handle_ReturnsNoDevices_WhenChildHasNoDevice()
    {
        // Act
        var result = await Get();

        // Assert
        var model = result.Value.ShouldBeOfType<ChildPolicyModel>();
        model.Shared.ShouldBe(DailyLimits.Unlimited);
        model.Devices.ShouldBeEmpty();
        model.Tag.ShouldBe(PolicyTag.For(0, []));
    }

    [Test]
    public async Task Handle_HidesStoredLimit_WhenDeviceIsNotLinked()
    {
        // Arrange
        var unlinked = Guid.NewGuid();
        var policy = ChildPolicy.Create(_familyId, _childId);
        var hour = EveryDay(60);
        policy.Replace(hour, [new(unlinked, hour)], Guid.NewGuid(), DateTimeOffset.UtcNow);
        _policies.FirstOrDefault(Arg.Any<ISpecification<ChildPolicy>>(), Cancellation).Returns(policy);
        _devices.List(_familyId, _childId, Cancellation).Returns([_deviceId]);

        // Act
        var result = await Get();

        // Assert
        var model = result.Value.ShouldBeOfType<ChildPolicyModel>();
        model.Shared.ShouldBe(hour);
        model.Devices.ShouldBe([new(_deviceId, DailyLimits.Unlimited)]);
        model.Tag.ShouldBe(PolicyTag.For(1, [_deviceId]));
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private ValueTask<GetPolicyResult> Get() => _handler.Handle(new GetPolicyQuery(_childId), Cancellation);
}
