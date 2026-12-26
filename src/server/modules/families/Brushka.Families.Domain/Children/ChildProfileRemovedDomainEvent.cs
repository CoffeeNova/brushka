using Brushka.BuildingBlocks.Domain;

namespace Brushka.Families.Domain.Children;

public sealed record ChildProfileRemovedDomainEvent(Guid FamilyId, Guid ChildId) : IDomainEvent;
