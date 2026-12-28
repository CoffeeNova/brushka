using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Accounts.MapAccount;
using Brushka.Devices.Domain.Accounts;
using Brushka.Families.Contracts.Children;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Brushka.Devices.UnitTests.Accounts;

public sealed class MapAccountHandlerTests
{
    private static readonly DateTimeOffset _now = new(2027, 1, 4, 12, 0, 0, TimeSpan.Zero);
    private readonly Guid _childId = Guid.NewGuid();
    private DeviceAccount _account = null!;
    private IRepository<DeviceAccount> _accounts = null!;
    private IChildProfiles _children = null!;
    private MapAccountHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _account = DeviceAccount.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new AccountReport("S-1-5-21-1-2-3-1001", "Masha", false)
        );
        _accounts = Substitute.For<IRepository<DeviceAccount>>();
        _accounts.GetById(_account.Id, Cancellation).Returns(_account);
        _children = Substitute.For<IChildProfiles>();
        _children.Exists(_account.FamilyId, _childId, Cancellation).Returns(true);
        var clock = new FakeTimeProvider(_now);
        _handler = new MapAccountHandler(_accounts, _children, clock, NullLogger<MapAccountHandler>.Instance);
    }

    [Test]
    public async Task Handle_SetsMappedSinceFromClock_WhenAccountIsMapped()
    {
        // Act
        await Map(_childId);

        // Assert
        _account.MappedSince.ShouldBe(_now);
    }

    [Test]
    public async Task Handle_MapsAccount_WhenChildExistsInAccountFamily()
    {
        // Act
        var result = await Map(_childId);

        // Assert
        result.Value.ShouldBeOfType<AccountMappingSaved>();
        _account.ChildId.ShouldBe(_childId);
        await _children.Received(1).Exists(_account.FamilyId, _childId, Cancellation);
    }

    [Test]
    public async Task Handle_ReplacesMapping_WhenAccountIsMappedToOtherChild()
    {
        // Arrange
        _account.MapTo(Guid.NewGuid(), DateTimeOffset.UtcNow);

        // Act
        await Map(_childId);

        // Assert
        _account.ChildId.ShouldBe(_childId);
    }

    [Test]
    public async Task Handle_UnmapsAccount_WhenChildIdIsNull()
    {
        // Arrange
        _account.MapTo(_childId, DateTimeOffset.UtcNow);

        // Act
        var result = await Map(childId: null);

        // Assert
        result.Value.ShouldBeOfType<AccountMappingSaved>();
        _account.ChildId.ShouldBeNull();
        _children.ReceivedCalls().ShouldBeEmpty();
    }

    [Test]
    public async Task Handle_KeepsMapping_WhenRequestIsRepeated()
    {
        // Arrange
        await Map(_childId);

        // Act
        var result = await Map(_childId);

        // Assert
        result.Value.ShouldBeOfType<AccountMappingSaved>();
        _account.ChildId.ShouldBe(_childId);
    }

    [TestCase(UnmappableTarget.UnknownAccount)]
    [TestCase(UnmappableTarget.RemovedAccount)]
    [TestCase(UnmappableTarget.OtherDevice)]
    [TestCase(UnmappableTarget.UnknownChild)]
    public async Task Handle_ReturnsNotFound_WhenAccountCannotBeMapped(UnmappableTarget target)
    {
        // Arrange
        if (target is UnmappableTarget.RemovedAccount)
            _account.MarkRemoved(DateTimeOffset.UtcNow);
        var command = new MapAccountCommand(
            target is UnmappableTarget.OtherDevice ? Guid.NewGuid() : _account.DeviceId,
            target is UnmappableTarget.UnknownAccount ? Guid.NewGuid() : _account.Id,
            target is UnmappableTarget.UnknownChild ? Guid.NewGuid() : _childId
        );

        // Act
        var result = await _handler.Handle(command, Cancellation);

        // Assert
        result.Value.ShouldBeOfType<NotFoundError>();
        _account.ChildId.ShouldBeNull();
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private ValueTask<MapAccountResult> Map(Guid? childId) =>
        _handler.Handle(new MapAccountCommand(_account.DeviceId, _account.Id, childId), Cancellation);

    public enum UnmappableTarget
    {
        UnknownAccount,
        RemovedAccount,
        OtherDevice,
        UnknownChild,
    }
}
