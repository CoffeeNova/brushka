using Brushka.BuildingBlocks.Application.Callers;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Domain.Devices;
using Mediator;

namespace Brushka.Devices.Application.Devices.GetCurrentDevice;

public sealed class GetCurrentDeviceHandler : IQueryHandler<GetCurrentDeviceQuery, GetCurrentDeviceResult>
{
    private readonly IReadRepository<Device> _devices;
    private readonly ICallerContext _caller;

    public GetCurrentDeviceHandler(IReadRepository<Device> devices, ICallerContext caller)
    {
        _devices = devices;
        _caller = caller;
    }

    public async ValueTask<GetCurrentDeviceResult> Handle(
        GetCurrentDeviceQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var device = await _devices.GetById(_caller.RequiredDeviceId, cancellationToken);
        return device is null ? new NotFoundError() : DeviceMapper.ToModel(device);
    }
}
