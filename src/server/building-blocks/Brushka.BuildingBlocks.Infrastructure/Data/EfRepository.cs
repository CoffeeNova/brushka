using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Domain;
using Microsoft.EntityFrameworkCore;

namespace Brushka.BuildingBlocks.Infrastructure.Data;

internal sealed class EfRepository<T, TContext> : EfRepositoryBase<T>, IRepository<T>
    where T : AggregateRoot
    where TContext : DbContext
{
    private readonly TContext _context;

    public EfRepository(TContext context)
    {
        _context = context;
    }

    protected override IQueryable<T> Aggregates => _context.Set<T>();

    public void Add(T aggregate) => _context.Set<T>().Add(aggregate);

    public void Remove(T aggregate) => _context.Set<T>().Remove(aggregate);
}
