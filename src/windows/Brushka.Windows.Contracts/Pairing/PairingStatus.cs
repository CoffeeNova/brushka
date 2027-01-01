using System.Text.Json.Serialization;

namespace Brushka.Windows.Contracts.Pairing;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "state")]
[JsonDerivedType(typeof(PairingPreparing), "preparing")]
[JsonDerivedType(typeof(PairingCode), "code")]
[JsonDerivedType(typeof(PairingUnavailable), "unavailable")]
[JsonDerivedType(typeof(PairingStopped), "stopped")]
[JsonDerivedType(typeof(PairingConnected), "connected")]
public closed record PairingStatus;

public sealed record PairingPreparing : PairingStatus;

public sealed record PairingCode(string UserCode, string Link) : PairingStatus
{
    // The code must not reach a log through a message that contains this record.
    public override string ToString() => nameof(PairingCode);
}

public sealed record PairingUnavailable : PairingStatus;

/// <summary>No more codes are issued until somebody asks for a new one.</summary>
public sealed record PairingStopped : PairingStatus;

/// <summary>The family name is null while it is not known.</summary>
public sealed record PairingConnected(string? FamilyName) : PairingStatus
{
    // The name must not reach a log through a message that contains this record.
    public override string ToString() => nameof(PairingConnected);
}
