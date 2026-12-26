using Brushka.Identity.Contracts.Devices;
using Mediator;

namespace Brushka.Identity.Application.Devices.CreateDeviceIdentity;

public sealed record CreateDeviceIdentityCommand(
    Guid DeviceId,
    Guid FamilyId,
    string PublicKey,
    DateTimeOffset NotAfter
) : ICommand<CreateDeviceIdentityResult>
{
    public override string ToString() => $"{nameof(CreateDeviceIdentityCommand)} {DeviceId}";
}
