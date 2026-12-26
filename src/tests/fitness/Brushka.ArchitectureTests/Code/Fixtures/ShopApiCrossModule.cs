using Brushka.ArchitectureTests.Fixtures.Billing.Contracts;
using Brushka.ArchitectureTests.Fixtures.BuildingBlocks.Application;
using Brushka.ArchitectureTests.Fixtures.Shared.Contracts;
using Brushka.ArchitectureTests.Fixtures.Shop.Application;

namespace Brushka.ArchitectureTests.Fixtures.Shop.Api.Endpoints;

public sealed class CrossModuleContractsEndpoint
{
    public IBillingContract? Contract { get; set; }
}

public sealed class OwnModuleEndpoint
{
    public ShopService? Own { get; set; }

    public BuildingBlockService? BuildingBlock { get; set; }

    public SharedDto? Dto { get; set; }
}
