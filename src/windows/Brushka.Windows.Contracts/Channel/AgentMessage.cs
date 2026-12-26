using System.Text.Json.Serialization;

namespace Brushka.Windows.Contracts.Channel;

// What an agent sends. No message asks the service to change anything.
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(AgentHello), "hello")]
[JsonDerivedType(typeof(AgentHeartbeat), "heartbeat")]
public closed record AgentMessage;

public sealed record AgentHello(int ProtocolVersion) : AgentMessage;

public sealed record AgentHeartbeat : AgentMessage;
