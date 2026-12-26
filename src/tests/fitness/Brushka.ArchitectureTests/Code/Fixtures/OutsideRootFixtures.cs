using Microsoft.EntityFrameworkCore;

namespace Brushka.ArchitectureTests.OutsideRootFixtures;

public sealed class OutsideRootIgnoringService
{
    public static IQueryable<string> Run(IQueryable<string> query) => query.IgnoreQueryFilters();
}
