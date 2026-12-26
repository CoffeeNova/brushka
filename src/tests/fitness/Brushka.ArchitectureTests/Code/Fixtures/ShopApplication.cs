using Brushka.ArchitectureTests.Fixtures.Billing.Api.Endpoints;
using Brushka.ArchitectureTests.Fixtures.Billing.Application;
using Brushka.ArchitectureTests.Fixtures.Billing.Contracts;
using Brushka.ArchitectureTests.Fixtures.Billing.Domain;
using Brushka.ArchitectureTests.Fixtures.Billing.Infrastructure;
using Brushka.ArchitectureTests.Fixtures.BuildingBlocks.Application;
using Brushka.ArchitectureTests.Fixtures.Shop.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Brushka.ArchitectureTests.Fixtures.Shop.Application;

public sealed class ShopService;

public sealed class OwnModuleApplication
{
    public CleanDomain? Own { get; set; }

    public BuildingBlockService? BuildingBlock { get; set; }
}

public sealed class ContractsApplication
{
    public IBillingContract? Contract { get; set; }
}

public sealed class NpgsqlApplication
{
    public NpgsqlConnection? Connection { get; set; }
}

public sealed class EfApplication
{
    public DbContext? Context { get; set; }
}

public sealed class AspNetApplication
{
    public HttpContext? Context { get; set; }
}

public sealed class CrossDomainApplication
{
    public BillingEntity? Other { get; set; }
}

public sealed class CrossApplicationApplication
{
    public BillingService? Other { get; set; }
}

public sealed class CrossInfrastructureApplication
{
    public BillingStore? Other { get; set; }
}

public sealed class CrossApiApplication
{
    public BillingEndpoint? Other { get; set; }
}
