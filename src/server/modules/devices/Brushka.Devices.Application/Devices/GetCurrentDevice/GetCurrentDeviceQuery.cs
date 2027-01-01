using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Devices.Models;
using Mediator;

namespace Brushka.Devices.Application.Devices.GetCurrentDevice;

public sealed record GetCurrentDeviceQuery : IQuery<GetCurrentDeviceResult>;

public union GetCurrentDeviceResult(CurrentDeviceModel, NotFoundError);
