using System.Text.Json.Serialization;

namespace Brushka.Windows.Contracts.Channel;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(AgentHello), "hello")]
[JsonDerivedType(typeof(AgentHeartbeat), "heartbeat")]
[JsonDerivedType(typeof(AgentStartPairing), "startPairing")]
public closed record AgentMessage;

public sealed record AgentHello(int ProtocolVersion) : AgentMessage;

public sealed record AgentHeartbeat : AgentMessage;

/// <summary>Asks for new codes after they have stopped.</summary>
public sealed record AgentStartPairing : AgentMessage;
