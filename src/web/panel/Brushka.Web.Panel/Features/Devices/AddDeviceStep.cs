using Brushka.Shared.Contracts.Devices;

namespace Brushka.Web.Panel.Features.Devices;

internal union AddDeviceStep(EnterCode, CheckDevice, NameDevice, UnfinishedPairing, NoAttemptsLeft, DeviceAdded);

internal sealed record EnterCode;

internal sealed record CheckDevice(PairingPreviewResponse Preview);

internal sealed record NameDevice;

// The API may have stored the name already and ignores a later one, so both values stay as they were sent.
internal sealed record UnfinishedPairing(string Code, string Name)
{
    // Null when the service is unavailable.
    public string? Description { get; init; }

    public override string ToString() => nameof(UnfinishedPairing);
}

internal sealed record NoAttemptsLeft;

internal sealed record DeviceAdded(Guid Id, string Name);
