using Brushka.BuildingBlocks.Contracts;
using Brushka.BuildingBlocks.Domain;

namespace Brushka.BuildingBlocks.Application.Events;

public interface IIntegrationEventDeclaration
{
    string Name { get; }

    Type DomainEventType { get; }

    IIntegrationEvent Map(IDomainEvent domainEvent);

    string Serialize(IIntegrationEvent integrationEvent);

    IIntegrationEvent Deserialize(string payload);
}
