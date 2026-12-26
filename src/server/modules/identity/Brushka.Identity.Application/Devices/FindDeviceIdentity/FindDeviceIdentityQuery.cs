using Brushka.Identity.Contracts.Devices;
using Mediator;

namespace Brushka.Identity.Application.Devices.FindDeviceIdentity;

public sealed record FindDeviceIdentityQuery(Guid DeviceId) : IQuery<FindDeviceIdentityResult>;
