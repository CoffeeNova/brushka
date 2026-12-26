using System.Security.Cryptography;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Identity.Application.Devices;
using Brushka.Identity.Contracts.Devices;
using Brushka.Identity.Domain.Devices;

namespace Brushka.Identity.UnitTests.Devices;

public sealed class DevicePublicKeysTests
{
    private readonly DevicePublicKeys _publicKeys = new();

    [Test]
    public void Normalize_ReturnsPem_WhenKeyIsRsa2048()
    {
        // Arrange
        var input = $"\r\n  {TestKeys.Rsa2048.ReplaceLineEndings("\r\n")}\r\n";
        var expected = DevicePublicKey.Parse(input).Value.ShouldBeOfType<DevicePublicKey>().Pem;

        // Act
        var result = _publicKeys.Normalize(input);

        // Assert
        result.Value.ShouldBeOfType<NormalizedDevicePublicKey>().Pem.ShouldBe(expected);
    }

    [Test]
    public void Normalize_ReturnsValidationError_WhenKeyIsPrivate()
    {
        // Arrange
        using var rsa = RSA.Create(2048);

        // Act
        var result = _publicKeys.Normalize(rsa.ExportPkcs8PrivateKeyPem());

        // Assert
        result.Value.ShouldBeOfType<ValidationError>();
    }

    [Test]
    public void Normalize_ReturnsValidationError_WhenKeyIsRsa1024()
    {
        // Arrange
        var pem = TestKeys.RsaPem(1024);

        // Act
        var result = _publicKeys.Normalize(pem);

        // Assert
        result.Value.ShouldBeOfType<ValidationError>();
    }

    [Test]
    public void Normalize_ReturnsValidationError_WhenKeyIsEcdsa()
    {
        // Arrange
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        // Act
        var result = _publicKeys.Normalize(ecdsa.ExportSubjectPublicKeyInfoPem());

        // Assert
        result.Value.ShouldBeOfType<ValidationError>();
    }

    [Test]
    public void Normalize_ReturnsValidationError_WhenTextIsEmpty()
    {
        // Act
        var result = _publicKeys.Normalize(string.Empty);

        // Assert
        result.Value.ShouldBeOfType<ValidationError>();
    }

    [Test]
    public void ToString_OmitsPem_WhenKeyIsPrinted()
    {
        // Arrange
        var key = new NormalizedDevicePublicKey(TestKeys.Rsa2048);
        var pemLines = key.Pem.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        // Act
        var text = key.ToString();

        // Assert
        pemLines.Any(line => text.Contains(line, StringComparison.Ordinal)).ShouldBeFalse();
    }
}
