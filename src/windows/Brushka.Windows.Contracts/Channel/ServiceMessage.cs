using System.Text.Json.Serialization;
using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Contracts.Channel;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ServiceWelcome), "welcome")]
[JsonDerivedType(typeof(ServiceTimeLeft), "timeLeft")]
[JsonDerivedType(typeof(ServicePairing), "pairing")]
[JsonDerivedType(typeof(ServiceOverlay), "overlay")]
public closed record ServiceMessage;

public sealed record ServiceWelcome(int ProtocolVersion) : ServiceMessage;

/// <summary>Whole minutes left today, or null when the service does not know.</summary>
public sealed record ServiceTimeLeft(int? Minutes) : ServiceMessage;

public sealed record ServicePairing(PairingStatus Status) : ServiceMessage;

public sealed record ServiceOverlay(bool IsShown) : ServiceMessage;
