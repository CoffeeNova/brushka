using Ardalis.Specification;
using Brushka.Windows.Domain;

namespace Brushka.Windows.Application.Data;

/// <summary>
/// Access to aggregates, tracked for changes unless the specification uses <c>AsNoTracking</c>.
/// Repositories never save; <see cref="IUnitOfWork"/> does.
/// </summary>
public interface IRepository<T>
    where T : AggregateRoot
{
    Task<T?> GetById(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<T>> List(ISpecification<T> specification, CancellationToken cancellationToken);

    void Add(T aggregate);

    void Remove(T aggregate);
}
