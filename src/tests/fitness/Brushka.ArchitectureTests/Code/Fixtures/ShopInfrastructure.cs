using Brushka.ArchitectureTests.Fixtures.Billing.Contracts;
using Brushka.ArchitectureTests.Fixtures.Billing.Domain;
using Brushka.ArchitectureTests.Fixtures.BuildingBlocks.Infrastructure;
using Brushka.ArchitectureTests.Fixtures.Shop.Application;

namespace Brushka.ArchitectureTests.Fixtures.Shop.Infrastructure;

public sealed class ShopStore;

public sealed class CrossModuleInfrastructure
{
    public BillingEntity? Other { get; set; }
}

public sealed class CrossModuleContractsInfrastructure
{
    public IBillingContract? Contract { get; set; }
}

public sealed class OwnModuleInfrastructure
{
    public ShopService? Own { get; set; }

    public SharedStore? BuildingBlock { get; set; }
}
