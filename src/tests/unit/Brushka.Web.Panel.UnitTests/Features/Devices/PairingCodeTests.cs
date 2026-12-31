using Brushka.Web.Panel.Features.Devices;

namespace Brushka.Web.Panel.UnitTests.Features.Devices;

public sealed class PairingCodeTests
{
    [TestCase("BCDF-GHJK")]
    [TestCase("bcdfghjk")]
    [TestCase(" bcdf ghjk ")]
    [TestCase("B-C-D-F-G-H-J-K")]
    public void Read_ReturnsCode_WhenTextIsACode(string text)
    {
        // Act
        var code = PairingCode.Read(text);

        // Assert
        code.ShouldBe("BCDF-GHJK");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("BCDF-GHJ")]
    [TestCase("BCDF-GHJKL")]
    [TestCase("ACDF-GHJK", Description = "vowel")]
    [TestCase("BCDF-GHJ1", Description = "digit")]
    [TestCase("BCDY-GHJK", Description = "letter outside the alphabet")]
    [TestCase("\u0412\u0421DF-GHJK", Description = "Cyrillic letters that look like B and C")]
    [TestCase("BCDF_GHJK")]
    [TestCase("BCDF\tGHJK")]
    public void Read_ReturnsNull_WhenTextIsNoCode(string? text)
    {
        // Act
        var code = PairingCode.Read(text);

        // Assert
        code.ShouldBeNull();
    }
}
