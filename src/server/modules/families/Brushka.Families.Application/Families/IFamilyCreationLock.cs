namespace Brushka.Families.Application.Families;

public interface IFamilyCreationLock
{
    Task Acquire(Guid parentId, CancellationToken cancellationToken);
}
