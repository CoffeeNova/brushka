using System.Security.Claims;
using Brushka.Identity.Contracts.Parents;

namespace Brushka.Identity.UnitTests.Parents;

public sealed class ParentPrincipalExtensionsTests
{
    [Test]
    public void ParentId_ReturnsGuid_WhenClaimHoldsGuid()
    {
        // Arrange
        var id = Guid.NewGuid();
        var principal = WithClaim("brushka_parent_id", id.ToString());

        // Act
        var result = principal.ParentId;

        // Assert
        result.ShouldBe(id);
    }

    [TestCase(null)]
    [TestCase("invalid")]
    public void ParentId_ReturnsNull_WhenClaimIsMissingOrMalformed(string? value)
    {
        // Arrange
        var principal = WithClaim("brushka_parent_id", value);

        // Act
        var result = principal.ParentId;

        // Assert
        result.ShouldBeNull();
    }

    [Test]
    public void IsEmailVerified_ReturnsTrue_WhenClaimIsTrue()
    {
        // Arrange
        var principal = WithClaim("brushka_email_verified", "true");

        // Act
        var result = principal.IsEmailVerified;

        // Assert
        result.ShouldBeTrue();
    }

    [TestCase(null)]
    [TestCase("false")]
    [TestCase("invalid")]
    public void IsEmailVerified_ReturnsFalse_WhenClaimIsMissingOrFalse(string? value)
    {
        // Arrange
        var principal = WithClaim("brushka_email_verified", value);

        // Act
        var result = principal.IsEmailVerified;

        // Assert
        result.ShouldBeFalse();
    }

    [Test]
    public void ParentId_ReturnsNull_WhenClaimIsOnlyInTokenIdentity()
    {
        // Arrange
        var principal = WithClaimInIdentityOfType("Federation");

        // Act
        var result = principal.ParentId;

        // Assert
        result.ShouldBeNull();
    }

    [Test]
    public void ParentId_ReturnsNull_WhenIdentityTypeDiffersInCase()
    {
        // Arrange
        var principal = WithClaimInIdentityOfType("brushka.parent");

        // Act
        var result = principal.ParentId;

        // Assert
        result.ShouldBeNull();
    }

    private static ClaimsPrincipal WithClaimInIdentityOfType(string identityType)
    {
        var claim = new Claim("brushka_parent_id", Guid.NewGuid().ToString());
        return new ClaimsPrincipal(new ClaimsIdentity([claim], identityType));
    }

    private static ClaimsPrincipal WithClaim(string type, string? value) =>
        new(new ClaimsIdentity(value is null ? [] : [new Claim(type, value)], "Brushka.Parent"));
}
