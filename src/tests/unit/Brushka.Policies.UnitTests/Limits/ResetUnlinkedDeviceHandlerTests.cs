using Ardalis.Specification;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Contracts.Accounts;
using Brushka.Policies.Application.Limits.ResetUnlinkedDevice;
using Brushka.Policies.Domain.Limits;
using Brushka.Shared.Policy.Limits;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using static Brushka.Policies.UnitTests.Limits.TestLimits;

namespace Brushka.Policies.UnitTests.Limits;

public sealed class ResetUnlinkedDeviceHandlerTests
{
    private static readonly DateTimeOffset _now = new(2026, 1, 5, 10, 0, 0, TimeSpan.Zero);
    private static readonly DailyLimits _hour = EveryDay(60);
    private readonly ChildAccountUnmapped _event = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    private IRepository<ChildPolicy> _policies = null!;
    private IRepository<ChildPolicyVersion> _versions = null!;
    private IChildDevices _devices = null!;
    private IModuleCommits _commits = null!;
    private ResetUnlinkedDeviceHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _policies = Substitute.For<IRepository<ChildPolicy>>();
        _versions = Substitute.For<IRepository<ChildPolicyVersion>>();
        _devices = Substitute.For<IChildDevices>();
        _commits = Substitute.For<IModuleCommits>();
        _devices.List(_event.FamilyId, _event.ChildId, Cancellation).Returns([]);
        _commits.Commit(Cancellation).Returns(new ChangesCommitted());
        _handler = new ResetUnlinkedDeviceHandler(
            _policies,
            _versions,
            _devices,
            _commits,
            new FakeTimeProvider(_now),
            new FakeLogger<ResetUnlinkedDeviceHandler>()
        );
    }

    [Test]
    public async Task Handle_ResetsLimit_WhenDeviceIsNoLongerLinked()
    {
        // Arrange
        var policy = Stored(_event.DeviceId);

        // Act
        await Handle();

        // Assert
        policy.Devices.ShouldBeEmpty();
        _versions
            .Received(1)
            .Add(Arg.Is<ChildPolicyVersion>(version => version.Reason == PolicyChangeReason.DeviceUnlinked));
        await _commits.Received(1).Commit(Cancellation);
    }

    [Test]
    public async Task Handle_ChangesNothing_WhenDeviceIsStillLinked()
    {
        // Arrange
        var policy = Stored(_event.DeviceId);
        _devices.List(_event.FamilyId, _event.ChildId, Cancellation).Returns([_event.DeviceId]);

        // Act
        await Handle();

        // Assert
        policy.Devices.ShouldHaveSingleItem();
        await _commits.DidNotReceive().Commit(Cancellation);
    }

    [Test]
    public async Task Handle_ChangesNothing_WhenChildHasNoPolicy()
    {
        // Act
        await Handle();

        // Assert
        _devices.ReceivedCalls().ShouldBeEmpty();
        await _commits.DidNotReceive().Commit(Cancellation);
    }

    [Test]
    public async Task Handle_ChangesNothing_WhenDeviceHasNoLimit()
    {
        // Arrange
        Stored(Guid.NewGuid());

        // Act
        await Handle();

        // Assert
        _devices.ReceivedCalls().ShouldBeEmpty();
        await _commits.DidNotReceive().Commit(Cancellation);
    }

    [Test]
    public async Task Handle_ReadsPolicyBeforeDevices_WhenCalled()
    {
        // Arrange
        Stored(_event.DeviceId);

        // Act
        await Handle();

        // Assert
        Received.InOrder(() =>
        {
            _policies.FirstOrDefault(Arg.Any<ISpecification<ChildPolicy>>(), Cancellation);
            _devices.List(_event.FamilyId, _event.ChildId, Cancellation);
        });
    }

    [Test]
    public async Task Handle_ReadsAgain_WhenCommitConflicts()
    {
        // Arrange
        Stored(_event.DeviceId);
        _commits.Commit(Cancellation).Returns(new ConflictError());
        _devices.List(_event.FamilyId, _event.ChildId, Cancellation).Returns([], [_event.DeviceId]);
        var reloaded = Policy(_event.DeviceId);
        _policies
            .FirstOrDefault(Arg.Any<ISpecification<ChildPolicy>>(), Cancellation)
            .Returns(Policy(_event.DeviceId), reloaded);

        // Act
        await Handle();

        // Assert
        reloaded.Devices.ShouldHaveSingleItem();
        await _commits.Received(1).Commit(Cancellation);
    }

    [Test]
    public async Task Handle_Throws_WhenThreeCommitsConflict()
    {
        // Arrange
        _policies
            .FirstOrDefault(Arg.Any<ISpecification<ChildPolicy>>(), Cancellation)
            .Returns(_ => Policy(_event.DeviceId));
        _commits.Commit(Cancellation).Returns(new ConflictError());

        // Act and Assert
        await Should.ThrowAsync<InvalidOperationException>(Handle);
        await _commits.Received(3).Commit(Cancellation);
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private ChildPolicy Policy(Guid deviceId)
    {
        var policy = ChildPolicy.Create(_event.FamilyId, _event.ChildId);
        policy.Replace(_hour, [new(deviceId, _hour)], Guid.NewGuid(), _now);
        return policy;
    }

    private ChildPolicy Stored(Guid deviceId)
    {
        var policy = Policy(deviceId);
        _policies.FirstOrDefault(Arg.Any<ISpecification<ChildPolicy>>(), Cancellation).Returns(policy);
        return policy;
    }

    private Task Handle() => _handler.Handle(_event, Cancellation);
}
