using Brushka.BuildingBlocks.Application.Callers;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Devices.Models;
using Brushka.Devices.Domain.Devices;
using Brushka.Families.Contracts.Families;
using Mediator;

namespace Brushka.Devices.Application.Devices.GetCurrentDevice;

public sealed class GetCurrentDeviceHandler : IQueryHandler<GetCurrentDeviceQuery, GetCurrentDeviceResult>
{
    private readonly IReadRepository<Device> _devices;
    private readonly IFamilyNames _names;
    private readonly ICallerContext _caller;

    public GetCurrentDeviceHandler(IReadRepository<Device> devices, IFamilyNames names, ICallerContext caller)
    {
        _devices = devices;
        _names = names;
        _caller = caller;
    }

    public async ValueTask<GetCurrentDeviceResult> Handle(
        GetCurrentDeviceQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var device = await _devices.GetById(_caller.RequiredDeviceId, cancellationToken);
        if (device is null)
            return new NotFoundError();

        if (await _names.Find(device.FamilyId, cancellationToken) is not { } familyName)
            return new NotFoundError();

        return new CurrentDeviceModel(DeviceMapper.ToModel(device), familyName);
    }
}
