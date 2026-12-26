using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Brushka.Windows.Infrastructure.Data;

// Used only by the EF Core tools to generate migrations.
internal sealed class LocalDbContextDesignFactory : IDesignTimeDbContextFactory<LocalDbContext>
{
    public LocalDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<LocalDbContext>();
        LocalDbContext.Configure(builder, Path.Combine(Path.GetTempPath(), "brushka-design.db"));
        return new LocalDbContext(builder.Options);
    }
}
