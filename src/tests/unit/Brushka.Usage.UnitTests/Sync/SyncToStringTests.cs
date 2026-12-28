using Brushka.Shared.Contracts.Sync;
using Brushka.Usage.Application.Sync.Models;
using Brushka.Usage.Application.Sync.SyncDevice;

namespace Brushka.Usage.UnitTests.Sync;

public sealed class SyncToStringTests
{
    private const string Sid = "S-1-5-21-1-2-3-1001";

    [Test]
    public void ToString_ContainsNoPersonalData_WhenContractsArePrinted()
    {
        // Arrange
        var interval = new SyncInterval(Guid.NewGuid(), Sid, DateTimeOffset.UtcNow, 1000);
        var account = new SyncAccount(Sid, Guid.NewGuid(), null);
        var response = new SyncResponse(DateTimeOffset.UtcNow, "Europe/Berlin", [account], [], []);
        object[] contracts = [interval, new SyncRequest([interval]), account, response];

        // Act
        var texts = contracts.Select(contract => contract.ToString());

        // Assert
        texts.ShouldBe([nameof(SyncInterval), nameof(SyncRequest), nameof(SyncAccount), nameof(SyncResponse)]);
    }

    [Test]
    public void ToString_ContainsNoPersonalData_WhenCommandAndModelArePrinted()
    {
        // Arrange
        var command = new SyncDeviceCommand([]);
        var model = new SyncDeviceModel(DateTimeOffset.UtcNow, "Europe/Berlin", [], [], []);

        // Act
        var texts = new[] { command.ToString(), model.ToString() };

        // Assert
        texts.ShouldBe([nameof(SyncDeviceCommand), nameof(SyncDeviceModel)]);
    }
}
