using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Identity.Application.Devices.Models;
using Brushka.Identity.Application.Devices.Specifications;
using Brushka.Identity.Domain.Devices;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Brushka.Identity.Application.Devices.IdentifyDevice;

public sealed class IdentifyDeviceHandler : IQueryHandler<IdentifyDeviceQuery, IdentifyDeviceResult>
{
    private readonly IReadRepository<DeviceIdentity> _identities;
    private readonly ILogger<IdentifyDeviceHandler> _logger;

    public IdentifyDeviceHandler(IReadRepository<DeviceIdentity> identities, ILogger<IdentifyDeviceHandler> logger)
    {
        _identities = identities;
        _logger = logger;
    }

    public async ValueTask<IdentifyDeviceResult> Handle(IdentifyDeviceQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var device = await _identities.FirstOrDefault(
            new DeviceIdentityByProviderAccount(query.Account),
            cancellationToken
        );
        if (device is null)
            return RefuseUnknown();
        if (device.Status != DeviceIdentityStatus.Active)
            return RefuseDeactivated(device);
        if (device.FamilyId != query.FamilyId)
            return RefuseFamily(device);

        return new IdentifiedDevice(device.DeviceId, device.FamilyId);
    }

    private NotFoundError RefuseUnknown()
    {
        _logger.LogInformation("Device token refused: unknown subject.");
        return new NotFoundError();
    }

    private NotFoundError RefuseDeactivated(RegisteredDevice device)
    {
        _logger.LogInformation("Device token refused: device {DeviceId} is deactivated.", device.DeviceId);
        return new NotFoundError();
    }

    private FamilyMismatchError RefuseFamily(RegisteredDevice device)
    {
        _logger.LogWarning(
            "Device token refused: family of device {DeviceId} differs from the registry.",
            device.DeviceId
        );
        return new FamilyMismatchError();
    }
}
