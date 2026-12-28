namespace Brushka.Policies.Contracts.Limits;

public interface IChildLimits
{
    /// <summary>A child without a stored policy has version 0 and no limits.</summary>
    Task<IReadOnlyList<ChildLimits>> List(
        Guid familyId,
        Guid deviceId,
        IReadOnlyList<Guid> childIds,
        CancellationToken cancellationToken
    );
}
