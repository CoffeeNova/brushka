using Brushka.BuildingBlocks.Contracts;

namespace Brushka.Devices.Contracts.Accounts;

public sealed record ChildAccountUnmapped(Guid FamilyId, Guid DeviceId, Guid ChildId) : IIntegrationEvent;
