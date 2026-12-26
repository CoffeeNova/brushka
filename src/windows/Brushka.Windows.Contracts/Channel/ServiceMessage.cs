using System.Text.Json.Serialization;

namespace Brushka.Windows.Contracts.Channel;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ServiceWelcome), "welcome")]
[JsonDerivedType(typeof(ServiceTimeLeft), "timeLeft")]
public closed record ServiceMessage;

public sealed record ServiceWelcome(int ProtocolVersion) : ServiceMessage;

/// <summary>Whole minutes left today, or null when the service does not know.</summary>
public sealed record ServiceTimeLeft(int? Minutes) : ServiceMessage;
