using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using Brushka.Windows.Agent.Resources;

namespace Brushka.Windows.Agent.UnitTests.Resources;

public sealed partial class AgentTextTests
{
    private static readonly string[] _translations = ["ru", "es", "fr", "it", "pt", "zh-Hans"];

    [TestCaseSource(nameof(_translations))]
    public void Resources_HaveSameKeysAndPlaceholders_WhenLanguageIsSupported(string language)
    {
        // Act
        var translation = Texts(new CultureInfo(language));

        // Assert
        var original = Texts(CultureInfo.InvariantCulture);
        translation.Keys.ShouldBe(original.Keys, ignoreOrder: true);
        translation.Values.ShouldAllBe(text => text.Length > 0);
        foreach (var (key, text) in original)
            Placeholders(translation[key]).ShouldBe(Placeholders(text), key);
    }

    [TestCase("ru-KZ", "ru")]
    [TestCase("pt-PT", "pt")]
    [TestCase("zh-CN", "zh-Hans")]
    [TestCase("zh-TW", "")]
    [TestCase("de-DE", "")]
    public void Get_UsesLanguageOfWindows_WhenTranslationExists(string windows, string expected)
    {
        // Act
        var about = AgentText.Get("About", new CultureInfo(windows));

        // Assert
        about.ShouldBe(AgentText.Get("About", new CultureInfo(expected)));
    }

    // Only what the resource file of this culture holds itself, without the fallback.
    private static Dictionary<string, string> Texts(CultureInfo culture) =>
        AgentText
            .Resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>()
            .ToDictionary(entry => (string)entry.Key, entry => (string)entry.Value!, StringComparer.Ordinal);

    private static List<string> Placeholders(string text) =>
        [.. Placeholder().Matches(text).Select(match => match.Value).Order(StringComparer.Ordinal)];

    [GeneratedRegex(@"\{[0-9]+\}")]
    private static partial Regex Placeholder();
}
