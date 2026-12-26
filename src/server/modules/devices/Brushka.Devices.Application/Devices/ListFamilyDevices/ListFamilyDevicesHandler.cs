using Brushka.BuildingBlocks.Application.Callers;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Domain.Devices;
using Mediator;

namespace Brushka.Devices.Application.Devices.ListFamilyDevices;

public sealed class ListFamilyDevicesHandler : IQueryHandler<ListFamilyDevicesQuery, ListFamilyDevicesResult>
{
    private readonly IReadRepository<Device> _devices;
    private readonly ICallerContext _caller;

    public ListFamilyDevicesHandler(IReadRepository<Device> devices, ICallerContext caller)
    {
        _devices = devices;
        _caller = caller;
    }

    public async ValueTask<ListFamilyDevicesResult> Handle(
        ListFamilyDevicesQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!_caller.IsMemberOf(query.FamilyId))
            return new NotFoundError();

        var devices = await _devices.List(new DevicesOfFamily(query.FamilyId), cancellationToken);
        return new FamilyDevicesModel([.. devices.Select(DeviceMapper.ToModel)]);
    }
}
