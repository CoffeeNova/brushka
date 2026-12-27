namespace Brushka.Families.Contracts.Families;

public interface IFamilyTimeZones
{
    /// <summary>IANA ID. Null also for a family outside the caller's family scope.</summary>
    Task<string?> Find(Guid familyId, CancellationToken cancellationToken);
}
