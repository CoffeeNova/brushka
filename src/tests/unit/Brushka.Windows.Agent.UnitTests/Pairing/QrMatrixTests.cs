using Brushka.Windows.Agent.Pairing;
using Net.Codecrete.QrCodeGenerator;

namespace Brushka.Windows.Agent.UnitTests.Pairing;

public sealed class QrMatrixTests
{
    private const string Link = "https://panel.example/devices/add?code=BCDF-GHJK";

    [Test]
    public void Encode_MatchesLibrary_WhenTextIsLink()
    {
        // Arrange
        var expected = QrCode.EncodeText(Link, QrCode.Ecc.Medium);

        // Act
        var matrix = QrMatrix.Encode(Link);

        // Assert
        matrix.Size.ShouldBe(expected.Size);
        for (var y = 0; y < expected.Size; y++)
        {
            for (var x = 0; x < expected.Size; x++)
                matrix.IsDark(x, y).ShouldBe(expected.GetModule(x, y), $"Module {x}, {y}");
        }
    }
}
