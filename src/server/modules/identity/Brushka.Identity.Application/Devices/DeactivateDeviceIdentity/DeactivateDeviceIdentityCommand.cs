using Brushka.Identity.Contracts.Devices;
using Mediator;

namespace Brushka.Identity.Application.Devices.DeactivateDeviceIdentity;

public sealed record DeactivateDeviceIdentityCommand(Guid DeviceId) : ICommand<DeactivateDeviceIdentityResult>;
