using System.Text.Json.Serialization;
using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Contracts.Channel;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    RespectRequiredConstructorParameters = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
)]
[JsonSerializable(typeof(AgentMessage))]
[JsonSerializable(typeof(ServiceMessage))]
[JsonSerializable(typeof(ResetRequest))]
[JsonSerializable(typeof(ResetReply))]
public sealed partial class ChannelJsonContext : JsonSerializerContext;
