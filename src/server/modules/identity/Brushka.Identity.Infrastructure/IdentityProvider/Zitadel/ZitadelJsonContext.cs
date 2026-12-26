using System.Text.Json.Serialization;
using Brushka.Identity.Infrastructure.IdentityProvider.Zitadel.Models;

namespace Brushka.Identity.Infrastructure.IdentityProvider.Zitadel;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SessionSearchRequest))]
[JsonSerializable(typeof(SessionSearchResponse))]
[JsonSerializable(typeof(TokenResponse))]
[JsonSerializable(typeof(CreateUserRequest))]
[JsonSerializable(typeof(SetMetadataRequest))]
[JsonSerializable(typeof(UserResponse))]
[JsonSerializable(typeof(AddKeyRequest))]
[JsonSerializable(typeof(AddKeyResponse))]
[JsonSerializable(typeof(KeySearchRequest))]
[JsonSerializable(typeof(KeySearchResponse))]
[JsonSerializable(typeof(OrganizationResponse))]
internal sealed partial class ZitadelJsonContext : JsonSerializerContext;
