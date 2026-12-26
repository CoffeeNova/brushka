using Brushka.ArchitectureTests.HandlerFixtures.Orders.Application;

namespace Brushka.ArchitectureTests.HandlerFixtures.Orders.Api;

public sealed class OrderEndpoint
{
    public PlaceOrderHandler? Handler { get; set; }
}
