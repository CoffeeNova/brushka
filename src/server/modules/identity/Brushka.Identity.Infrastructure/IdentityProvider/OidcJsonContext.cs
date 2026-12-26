using System.Text.Json.Serialization;
using Brushka.Identity.Infrastructure.IdentityProvider.Models;

namespace Brushka.Identity.Infrastructure.IdentityProvider;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(UserInfoResponse))]
internal sealed partial class OidcJsonContext : JsonSerializerContext;
