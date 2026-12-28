namespace Brushka.Families.Contracts.Children;

public interface IChildProfiles
{
    /// <summary>
    /// False also for a family outside the caller's family scope.
    /// </summary>
    Task<bool> Exists(Guid familyId, Guid childId, CancellationToken cancellationToken);

    /// <summary>
    /// Empty for a family outside the caller's family scope.
    /// </summary>
    Task<IReadOnlyList<Guid>> ListExisting(
        Guid familyId,
        IReadOnlyList<Guid> childIds,
        CancellationToken cancellationToken
    );

    /// <summary>
    /// Null also for a child outside the caller's family scope.
    /// </summary>
    Task<Guid?> FindFamily(Guid childId, CancellationToken cancellationToken);
}
