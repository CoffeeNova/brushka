namespace Brushka.Devices.Application.Pairing.Models;

public sealed record PairingIdentityModel(
    Guid DeviceId,
    string Subject,
    string KeyId,
    Uri TokenEndpoint,
    string AssertionAudience,
    IReadOnlyList<string> Scopes
);
