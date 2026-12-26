using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Application.Devices.Models;
using Mediator;

namespace Brushka.Devices.Application.Devices.ListFamilyDevices;

public sealed record ListFamilyDevicesQuery(Guid FamilyId) : IQuery<ListFamilyDevicesResult>;

public sealed record FamilyDevicesModel(IReadOnlyList<DeviceModel> Devices);

public union ListFamilyDevicesResult(FamilyDevicesModel, NotFoundError);
