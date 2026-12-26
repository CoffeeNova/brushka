using System.Text.Json.Serialization;
using Brushka.Identity.Infrastructure.IdentityProvider.Json;

namespace Brushka.Identity.Infrastructure.IdentityProvider.Models;

internal sealed record UserInfoResponse(
    string? Sub,
    string? Email,
    [property: JsonConverter(typeof(BooleanOrNullConverter))] bool? EmailVerified,
    [property: JsonConverter(typeof(StringOrNullConverter))] string? GivenName
);
