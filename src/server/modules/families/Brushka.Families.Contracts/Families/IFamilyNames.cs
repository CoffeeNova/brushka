namespace Brushka.Families.Contracts.Families;

public interface IFamilyNames
{
    Task<string?> Find(Guid familyId, CancellationToken cancellationToken);
}
