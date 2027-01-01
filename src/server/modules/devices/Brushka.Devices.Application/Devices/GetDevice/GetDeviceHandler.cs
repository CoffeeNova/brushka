using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Domain.Devices;
using Mediator;

namespace Brushka.Devices.Application.Devices.GetDevice;

public sealed class GetDeviceHandler : IQueryHandler<GetDeviceQuery, GetDeviceResult>
{
    private readonly IReadRepository<Device> _devices;

    public GetDeviceHandler(IReadRepository<Device> devices)
    {
        _devices = devices;
    }

    public async ValueTask<GetDeviceResult> Handle(GetDeviceQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var device = await _devices.GetById(query.DeviceId, cancellationToken);
        return device is null ? new NotFoundError() : DeviceMapper.ToModel(device);
    }
}
