using System.Globalization;
using Brushka.Web.Panel.Session;
using Brushka.Web.Panel.Shell;
using Bunit;

namespace Brushka.Web.Panel.UnitTests.Shell;

public sealed class PanelLanguageTests
{
    [TestCase("ru", "ru")]
    [TestCase("ru-KZ", "ru")]
    [TestCase("en-GB", "en")]
    [TestCase("fr", "en")]
    [TestCase("", "en")]
    public void Of_ReturnsLanguageOfTexts_WhenCultureIsGiven(string culture, string expected)
    {
        // Act
        var language = PanelLanguage.Of(CultureInfo.GetCultureInfo(culture));

        // Assert
        language.ShouldBe(expected);
    }

    [TestCase("ru", "Войти")]
    [TestCase("ru-KZ", "Войти")]
    [TestCase("en-GB", "Sign in")]
    [TestCase("fr", "Sign in")]
    [TestCase("", "Sign in")]
    public async Task Render_ShowsTextInLanguage_WhenCultureIsSet(string culture, string expected)
    {
        // Arrange
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        await using var context = new PanelContext();

        // Act
        var app = context.Open("/", new SignedOut());

        // Assert
        app.Find("main button").TextContent.ShouldBe(expected);
    }
}
