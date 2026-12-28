using Ardalis.Specification;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Accounts;
using Brushka.Devices.Contracts.Accounts;
using Brushka.Devices.Domain.Accounts;
using Brushka.Devices.Domain.Devices;

namespace Brushka.Devices.UnitTests.Accounts;

public sealed class MappedAccountsTests
{
    private const string Sid = "S-1-5-21-1-2-3-1001";
    private static readonly DateTimeOffset _now = new(2027, 1, 4, 12, 0, 0, TimeSpan.Zero);
    private readonly Guid _familyId = Guid.NewGuid();
    private readonly Guid _deviceId = Guid.NewGuid();

    [Test]
    public void IsSatisfiedBy_MatchesMappedAccountsOfDevice_WhenAccountsDiffer()
    {
        // Arrange
        var mapped = Mapped(_deviceId);
        var removed = Mapped(_deviceId);
        removed.MarkRemoved(_now);
        var unmapped = Account(_deviceId);
        var otherDevice = Mapped(Guid.NewGuid());
        var specification = new MappedAccountsOfDevice(_deviceId);

        // Act
        var matching = new[] { mapped, removed, unmapped, otherDevice }.Where(specification.IsSatisfiedBy);

        // Assert
        matching.ShouldBe([mapped, removed]);
    }

    [Test]
    public async Task Find_ReturnsNotFound_WhenDeviceRowIsMissing()
    {
        // Arrange
        var devices = Substitute.For<IReadRepository<Device>>();
        var accounts = Substitute.For<IReadRepository<DeviceAccount>>();
        devices.GetById(_deviceId, Cancellation).Returns((Device?)null);
        var mappedAccounts = new MappedAccounts(devices, accounts);

        // Act
        var result = await mappedAccounts.Find(_deviceId, Cancellation);

        // Assert
        result.Value.ShouldBeOfType<NotFoundError>();
        await accounts
            .DidNotReceive()
            .List(Arg.Any<ISpecification<DeviceAccount, MappedAccount>>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public void ToString_HidesSid_WhenAccountIsPrinted()
    {
        // Arrange
        var account = new MappedAccount(Guid.NewGuid(), Sid, Guid.NewGuid(), _now);
        var model = new MappedAccountsModel(_familyId, [account]);

        // Act
        var texts = new[] { account.ToString(), model.ToString() };

        // Assert
        texts.ShouldBe([nameof(MappedAccount), nameof(MappedAccountsModel)]);
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private DeviceAccount Mapped(Guid deviceId)
    {
        var account = Account(deviceId);
        account.MapTo(Guid.NewGuid(), _now);
        return account;
    }

    private DeviceAccount Account(Guid deviceId) =>
        DeviceAccount.Create(_familyId, deviceId, new AccountReport(Sid, "Masha", false));
}
