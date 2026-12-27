using System.Text.Json.Serialization;

namespace Brushka.Windows.Contracts.Channel;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    RespectRequiredConstructorParameters = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
)]
[JsonSerializable(typeof(AgentMessage))]
[JsonSerializable(typeof(ServiceMessage))]
public sealed partial class ChannelJsonContext : JsonSerializerContext;
