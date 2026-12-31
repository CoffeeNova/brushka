using Brushka.Web.Panel.Ui;

namespace Brushka.Web.Panel.UnitTests.Ui;

public sealed class NameCheckTests
{
    private const int Limit = 40;
    private const string FortyLetters = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    [TestCase("", NameProblem.Empty)]
    [TestCase("   ", NameProblem.Empty)]
    [TestCase(FortyLetters, NameProblem.None)]
    [TestCase($"  {FortyLetters}  ", NameProblem.None)]
    [TestCase($"{FortyLetters}a", NameProblem.TooLong)]
    [TestCase("a\tb", NameProblem.BadCharacters)]
    [TestCase("a\u200Bb", NameProblem.BadCharacters)]
    [TestCase("a\u2028b", NameProblem.BadCharacters)]
    [TestCase("a\u2029b", NameProblem.BadCharacters)]
    [TestCase("Mia 🙂", NameProblem.None)]
    [TestCase("Лёва", NameProblem.None)]
    [TestCase("<b>Mia</b>", NameProblem.None)]
    public void Of_ReturnsProblem_WhenNameIsChecked(string name, NameProblem expected)
    {
        // Act
        var problem = NameCheck.Of(name, Limit);

        // Assert
        problem.ShouldBe(expected);
    }

    // Not a test case: an attribute stores its text as UTF-8, which cannot hold half a surrogate pair.
    [Test]
    public void Of_ReturnsBadCharacters_WhenSurrogateIsAlone()
    {
        // Act
        var problem = NameCheck.Of("a" + (char)0xD800, Limit);

        // Assert
        problem.ShouldBe(NameProblem.BadCharacters);
    }
}
