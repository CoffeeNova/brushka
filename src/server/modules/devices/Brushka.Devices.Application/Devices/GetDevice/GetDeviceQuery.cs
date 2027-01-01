using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Devices.Models;
using Mediator;

namespace Brushka.Devices.Application.Devices.GetDevice;

public sealed record GetDeviceQuery(Guid DeviceId) : IQuery<GetDeviceResult>;

public union GetDeviceResult(DeviceModel, NotFoundError);
