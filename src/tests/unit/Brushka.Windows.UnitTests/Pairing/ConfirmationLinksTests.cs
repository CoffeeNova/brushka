using Brushka.Windows.Application.Pairing;
using Microsoft.Extensions.Options;

namespace Brushka.Windows.UnitTests.Pairing;

public sealed class ConfirmationLinksTests
{
    [Test]
    public void ForCode_AppendsCode_WhenPageIsValid()
    {
        // Arrange
        var options = new PairingOptions { ConfirmationPage = "https://panel.example/devices/add" };
        var links = new ConfirmationLinks(Options.Create(options));

        // Act
        var link = links.ForCode("BCDF-GHJK");

        // Assert
        link.ShouldBe("https://panel.example/devices/add?code=BCDF-GHJK");
    }
}
