using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Contracts.Accounts;
using Brushka.Families.Contracts.Children;
using Brushka.Policies.Application.Limits.RemovePolicy;
using Brushka.Policies.Application.Limits.ResetUnlinkedDevice;
using Brushka.Policies.Application.Limits.SavePolicy;
using Brushka.Policies.Domain.Limits;
using Brushka.Shared.Policy.Limits;
using static Brushka.Policies.UnitTests.Limits.TestLimits;

namespace Brushka.Policies.UnitTests.Limits;

public sealed class SavedPolicyCheckTests
{
    private static readonly DailyLimits _hour = EveryDay(60);
    private readonly Guid _familyId = Guid.NewGuid();
    private readonly Guid _childId = Guid.NewGuid();
    private readonly Guid _linked = Guid.NewGuid();
    private readonly Guid _unlinked = Guid.NewGuid();
    private IChildProfiles _children = null!;
    private IPolicyRemoval _removal = null!;
    private IUnlinkedDeviceReset _reset = null!;
    private SavedPolicyCheck _check = null!;

    [SetUp]
    public void SetUp()
    {
        _children = Substitute.For<IChildProfiles>();
        _removal = Substitute.For<IPolicyRemoval>();
        _reset = Substitute.For<IUnlinkedDeviceReset>();
        var devices = Substitute.For<IChildDevices>();
        devices.List(_familyId, _childId, Cancellation).Returns([_linked]);
        _children.FindFamily(_childId, Cancellation).Returns(_familyId);
        _check = new SavedPolicyCheck(_children, devices, _removal, _reset);
    }

    [Test]
    public async Task Run_RemovesPolicy_WhenChildIsGone()
    {
        // Arrange
        _children.FindFamily(_childId, Cancellation).Returns((Guid?)null);

        // Act
        var result = await _check.Run(Policy(_linked), Cancellation);

        // Assert
        result.Value.ShouldBeOfType<NotFoundError>();
        await _removal.Received(1).Remove(_familyId, _childId, Cancellation);
        _reset.ReceivedCalls().ShouldBeEmpty();
    }

    [Test]
    public async Task Run_ResetsOnlyUnlinkedDevice_WhenOneIsNoLongerLinked()
    {
        // Act
        var result = await _check.Run(Policy(_linked, _unlinked), Cancellation);

        // Assert
        result.Value.ShouldBeOfType<SavedPolicyKept>();
        await _reset.Received(1).Reset(_familyId, _childId, _unlinked, Cancellation);
        await _reset.DidNotReceive().Reset(_familyId, _childId, _linked, Cancellation);
        _removal.ReceivedCalls().ShouldBeEmpty();
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private ChildPolicy Policy(params Guid[] deviceIds)
    {
        var policy = ChildPolicy.Create(_familyId, _childId);
        policy.Replace(_hour, [.. deviceIds.Select(id => new DeviceLimits(id, _hour))], Guid.NewGuid(), default);
        return policy;
    }
}
