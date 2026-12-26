using System.Security.Cryptography;
using Brushka.Identity.Api.Authentication;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Brushka.Identity.IntegrationTests.Authentication;

public sealed class BearerValidationTests
{
    private const string Issuer = "https://issuer.test";
    private const string Audience = "aud";

    [Test]
    public async Task Parameters_LeaveCallerIdentityTypeUnset_WhenTokenIsValidated()
    {
        // Arrange
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa);
        var token = CreateToken(key);
        var parameters = BearerValidation.Parameters(Audience);
        parameters.ValidIssuer = Issuer;
        parameters.IssuerSigningKey = key;

        // Act
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, parameters);

        // Assert
        result.IsValid.ShouldBeTrue();
        var type = result.ClaimsIdentity.AuthenticationType;
        // The JWT handler's default is the literal text below; the constant is not public on this target.
        type.ShouldBe("AuthenticationTypes.Federation");
        type.ShouldNotBe("Brushka.Parent", $"AuthenticationType is '{type}'");
        type.ShouldNotBe("Brushka.Device", $"AuthenticationType is '{type}'");
    }

    private static string CreateToken(RsaSecurityKey key) =>
        new JsonWebTokenHandler().CreateToken(
            new SecurityTokenDescriptor
            {
                Issuer = Issuer,
                Audience = Audience,
                Expires = DateTime.UtcNow.AddMinutes(5),
                SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256),
            }
        );
}
