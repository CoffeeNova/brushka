using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Devices.GetDevice;
using Brushka.Devices.Domain.Devices;

namespace Brushka.Devices.UnitTests.Devices;

public sealed class GetDeviceHandlerTests
{
    [Test]
    public async Task Handle_ReturnsNotFound_WhenDeviceIsNotVisible()
    {
        // Arrange
        var handler = new GetDeviceHandler(Substitute.For<IReadRepository<Device>>());

        // Act
        var result = await handler.Handle(
            new GetDeviceQuery(Guid.NewGuid()),
            TestContext.CurrentContext.CancellationToken
        );

        // Assert
        result.Value.ShouldBeOfType<NotFoundError>();
    }
}
