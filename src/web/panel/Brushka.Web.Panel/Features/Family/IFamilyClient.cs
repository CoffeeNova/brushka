using Brushka.Shared.Contracts.Families;

namespace Brushka.Web.Panel.Features.Family;

internal interface IFamilyClient
{
    Task<CreateFamilyResult> CreateFamily(string name, string timeZone, CancellationToken cancellationToken);

    Task<AddChildResult> AddChild(Guid familyId, string name, CancellationToken cancellationToken);

    Task<RenameChildResult> RenameChild(
        Guid familyId,
        FamilyChildResponse child,
        string name,
        CancellationToken cancellationToken
    );

    Task<RemoveChildResult> RemoveChild(Guid familyId, Guid childId, CancellationToken cancellationToken);

    Task<DevicePresenceResult> FindDevices(Guid familyId, CancellationToken cancellationToken);
}
