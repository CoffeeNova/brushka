using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Application.Server;
using Microsoft.Extensions.Options;

namespace Brushka.Windows.UnitTests.Pairing;

public sealed class PairingOptionsValidatorTests
{
    [TestCase("https://panel.example/devices/add", ServerAddressPolicy.HttpsOnly)]
    [TestCase("http://localhost:5090/devices/add", ServerAddressPolicy.AllowHttp)]
    public void Validate_Succeeds_WhenPageIsValid(string page, ServerAddressPolicy policy)
    {
        // Act
        var result = Validate(page, policy);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [TestCase("http://localhost:5090/devices/add")]
    [TestCase(null)]
    [TestCase(" ")]
    [TestCase("/devices/add")]
    [TestCase("ftp://panel.example/x")]
    [TestCase("https://user@panel.example/x")]
    [TestCase("https://panel.example/x?a=1")]
    [TestCase("https://panel.example/x?")]
    [TestCase("https://panel.example/x#a")]
    [TestCase("https://panel.example/x#")]
    public void Validate_Fails_WhenPageIsInvalid(string? page)
    {
        // Act
        var result = Validate(page, ServerAddressPolicy.HttpsOnly);

        // Assert
        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("Pairing:ConfirmationPage");
    }

    private static ValidateOptionsResult Validate(string? page, ServerAddressPolicy policy) =>
        new PairingOptionsValidator(policy).Validate(null, new PairingOptions { ConfirmationPage = page });
}
