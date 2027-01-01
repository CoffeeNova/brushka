using Brushka.BuildingBlocks.Application.Callers;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Devices.GetCurrentDevice;
using Brushka.Devices.Application.Devices.Models;
using Brushka.Devices.Domain.Devices;
using Brushka.Families.Contracts.Families;

namespace Brushka.Devices.UnitTests.Devices;

public sealed class GetCurrentDeviceHandlerTests
{
    private readonly Device _device = TestDevices.Create();
    private IReadRepository<Device> _devices = null!;
    private IFamilyNames _names = null!;
    private GetCurrentDeviceHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _devices = Substitute.For<IReadRepository<Device>>();
        _names = Substitute.For<IFamilyNames>();
        var caller = Substitute.For<ICallerContext>();
        caller.Caller.Returns(new DeviceCaller(_device.Id));
        _devices.GetById(_device.Id, Cancellation).Returns(_device);
        _names.Find(_device.FamilyId, Cancellation).Returns("Test family");
        _handler = new GetCurrentDeviceHandler(_devices, _names, caller);
    }

    [Test]
    public async Task Handle_ReturnsDeviceWithFamilyName_WhenBothExist()
    {
        // Act
        var result = await Handle();

        // Assert
        var model = result.Value.ShouldBeOfType<CurrentDeviceModel>();
        model.Device.Id.ShouldBe(_device.Id);
        model.FamilyName.ShouldBe("Test family");
    }

    [Test]
    public async Task Handle_ReturnsNotFound_WhenDeviceIsMissing()
    {
        // Arrange
        _devices.GetById(_device.Id, Cancellation).Returns((Device?)null);

        // Act
        var result = await Handle();

        // Assert
        result.Value.ShouldBeOfType<NotFoundError>();
        _names.ReceivedCalls().ShouldBeEmpty();
    }

    [Test]
    public async Task Handle_ReturnsNotFound_WhenFamilyNameIsMissing()
    {
        // Arrange
        _names.Find(_device.FamilyId, Cancellation).Returns((string?)null);

        // Act
        var result = await Handle();

        // Assert
        result.Value.ShouldBeOfType<NotFoundError>();
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private ValueTask<GetCurrentDeviceResult> Handle() => _handler.Handle(new GetCurrentDeviceQuery(), Cancellation);
}
