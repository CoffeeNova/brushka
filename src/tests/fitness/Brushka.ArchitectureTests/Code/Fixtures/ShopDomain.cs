using Ardalis.Specification;
using Brushka.ArchitectureTests.Fixtures.Billing.Api.Endpoints;
using Brushka.ArchitectureTests.Fixtures.Billing.Application;
using Brushka.ArchitectureTests.Fixtures.Billing.Contracts;
using Brushka.ArchitectureTests.Fixtures.Billing.Domain;
using Brushka.ArchitectureTests.Fixtures.Billing.Infrastructure;
using Brushka.ArchitectureTests.Fixtures.BuildingBlocks.Domain;
using Brushka.ArchitectureTests.Fixtures.Shared.Contracts;
using Mediator;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Brushka.ArchitectureTests.Fixtures.Shop.Domain;

public sealed class CleanDomain;

public sealed class EfDomain
{
    public DbContext? Context { get; set; }
}

public sealed class AspNetDomain
{
    public HttpContext? Context { get; set; }
}

public sealed class SpecificationDomain
{
    public ISpecification<string>? Specification { get; set; }
}

public sealed class MediatorDomain
{
    public IMessage? Message { get; set; }
}

public sealed class CrossModuleDomain
{
    public BillingEntity? Other { get; set; }
}

public sealed class ContractsDomain
{
    public IBillingContract? Contract { get; set; }
}

public sealed class CrossApplicationDomain
{
    public BillingService? Other { get; set; }
}

public sealed class CrossInfrastructureDomain
{
    public BillingStore? Other { get; set; }
}

public sealed class CrossApiDomain
{
    public BillingEndpoint? Other { get; set; }
}

public sealed class OwnModuleDomain
{
    public CleanDomain? Own { get; set; }

    public BuildingBlockEntity? BuildingBlock { get; set; }
}

// The code rule exempts Shared on purpose; the project allowlist forbids a Domain project referencing Shared.
public sealed class SharedDomain
{
    public SharedDto? Dto { get; set; }
}
