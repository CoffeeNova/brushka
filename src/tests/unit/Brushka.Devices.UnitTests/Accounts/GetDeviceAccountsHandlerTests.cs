using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Accounts.GetDeviceAccounts;
using Brushka.Devices.Domain.Accounts;
using Brushka.Devices.Domain.Devices;

namespace Brushka.Devices.UnitTests.Accounts;

public sealed class GetDeviceAccountsHandlerTests
{
    [Test]
    public async Task Handle_ReturnsNotFound_WhenDeviceIsNotVisible()
    {
        // Arrange
        var accounts = Substitute.For<IReadRepository<DeviceAccount>>();
        var handler = new GetDeviceAccountsHandler(Substitute.For<IReadRepository<Device>>(), accounts);

        // Act
        var result = await handler.Handle(
            new GetDeviceAccountsQuery(Guid.NewGuid()),
            TestContext.CurrentContext.CancellationToken
        );

        // Assert
        result.Value.ShouldBeOfType<NotFoundError>();
        accounts.ReceivedCalls().ShouldBeEmpty();
    }
}
