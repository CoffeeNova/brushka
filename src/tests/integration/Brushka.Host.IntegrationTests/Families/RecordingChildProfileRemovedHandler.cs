using System.Collections.Concurrent;
using Brushka.BuildingBlocks.Application.Events;
using Brushka.Families.Contracts.Children;

namespace Brushka.Host.IntegrationTests.Families;

internal sealed class RecordingChildProfileRemovedHandler : IIntegrationEventHandler<ChildProfileRemoved>
{
    private readonly ConcurrentQueue<ChildProfileRemoved> _events;

    public RecordingChildProfileRemovedHandler(ConcurrentQueue<ChildProfileRemoved> events)
    {
        _events = events;
    }

    public Task Handle(ChildProfileRemoved integrationEvent, CancellationToken cancellationToken)
    {
        _events.Enqueue(integrationEvent);
        return Task.CompletedTask;
    }
}
