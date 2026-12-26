using Brushka.ArchitectureTests.LookalikeMediator;

namespace Brushka.ArchitectureTests.HandlerFixtures.Orders.Application;

// Implements an interface that is named like a Mediator handler but is not one.
public sealed class LookalikeHandler : ICommandHandler<string>;
