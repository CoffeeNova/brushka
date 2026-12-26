using Brushka.Identity.Domain.Devices;

namespace Brushka.Identity.Application.Devices.Models;

public sealed record RegisteredDevice(Guid DeviceId, Guid FamilyId, DeviceIdentityStatus Status);
