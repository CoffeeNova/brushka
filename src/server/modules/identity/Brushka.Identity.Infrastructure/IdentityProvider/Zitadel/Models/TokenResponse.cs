using System.Text.Json.Serialization;

namespace Brushka.Identity.Infrastructure.IdentityProvider.Zitadel.Models;

internal sealed record TokenResponse(
    [property: JsonPropertyName("access_token")] string? AccessToken,
    [property: JsonPropertyName("expires_in")] long ExpiresIn
);
