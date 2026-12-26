using Brushka.BuildingBlocks.Domain;
using Brushka.BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Brushka.ArchitectureTests.OptOutFixtures
{
    public sealed class OptOutEntity : IFamilyOwned
    {
        public Guid FamilyId { get; init; }
    }
}

namespace Brushka.ArchitectureTests.OptOutFixtures.Families.Application
{
    public sealed class ApplicationOptOutCaller
    {
        public static IQueryable<OptOutEntity> Run(DbSet<OptOutEntity> set) => set.AcrossFamilies();
    }
}

namespace Brushka.ArchitectureTests.OptOutFixtures.Families.Api
{
    public sealed class ApiOptOutCaller
    {
        public static IQueryable<OptOutEntity> Run(DbSet<OptOutEntity> set) => set.AcrossFamilies();
    }
}

namespace Brushka.ArchitectureTests.OptOutFixtures.Host
{
    public sealed class HostOptOutCaller
    {
        public static IQueryable<OptOutEntity> Run(DbSet<OptOutEntity> set) => set.AcrossFamilies();
    }
}

// Host is not a module, so its Infrastructure namespace is not allowed to opt out.
namespace Brushka.ArchitectureTests.OptOutFixtures.Host.Infrastructure
{
    public sealed class HostInfrastructureOptOutCaller
    {
        public static IQueryable<OptOutEntity> Run(DbSet<OptOutEntity> set) => set.AcrossFamilies();
    }
}

namespace Brushka.ArchitectureTests.OptOutFixtures.Families.Infrastructure
{
    public sealed class InfrastructureOptOutCaller
    {
        public static IQueryable<OptOutEntity> Run(DbSet<OptOutEntity> set) => set.AcrossFamilies();
    }
}
