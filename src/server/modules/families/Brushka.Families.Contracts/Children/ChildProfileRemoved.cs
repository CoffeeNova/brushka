using Brushka.BuildingBlocks.Contracts;

namespace Brushka.Families.Contracts.Children;

public sealed record ChildProfileRemoved(Guid FamilyId, Guid ChildId) : IIntegrationEvent;
