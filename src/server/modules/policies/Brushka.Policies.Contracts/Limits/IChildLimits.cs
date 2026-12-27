namespace Brushka.Policies.Contracts.Limits;

public interface IChildLimits
{
    /// <summary>One entry per child ID, in the order given. Version 0 and unlimited without a stored policy.</summary>
    Task<IReadOnlyList<ChildLimits>> List(
        Guid familyId,
        Guid deviceId,
        IReadOnlyList<Guid> childIds,
        CancellationToken cancellationToken
    );
}
