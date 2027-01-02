using System.Text.Json.Serialization;

namespace Brushka.Windows.Contracts.Channel;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(AgentHello), "hello")]
[JsonDerivedType(typeof(AgentHeartbeat), "heartbeat")]
[JsonDerivedType(typeof(AgentStartPairing), "startPairing")]
[JsonDerivedType(typeof(AgentOverlayShown), "overlayShown")]
public closed record AgentMessage;

public sealed record AgentHello(int ProtocolVersion) : AgentMessage;

public sealed record AgentHeartbeat : AgentMessage;

public sealed record AgentStartPairing : AgentMessage;

public sealed record AgentOverlayShown : AgentMessage;
