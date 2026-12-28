using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Brushka.Web.Panel.UnitTests.Texts;

public sealed partial class TextFileTests
{
    private const string EnglishFiles = "*Text.resx";

    private static readonly string _panel = Path.Combine(SourceFolder(), "web", "panel", "Brushka.Web.Panel");

    [Test]
    public void RussianFiles_MatchEnglish_WhenTextsAreCompared()
    {
        // Act
        var files = Files(EnglishFiles);
        var problems = files.SelectMany(Differences).ToList();

        // Assert
        files.ShouldNotBeEmpty();
        problems.ShouldBeEmpty();
    }

    [Test]
    public async Task UsedKeys_ExistInTheirFolder_WhenCodeIsScanned()
    {
        // Act
        List<TextUse> uses = [];
        foreach (var file in Files("*.razor").Concat(Files("*.cs")))
            uses.AddRange(await FindUses(file));

        // Assert
        uses.ShouldNotBeEmpty();
        uses.Where(use => !IsDefined(use)).ShouldBeEmpty();
    }

    private static IEnumerable<string> Differences(string englishFile)
    {
        var english = Texts(englishFile);
        var russian = Texts(Path.ChangeExtension(englishFile, ".ru.resx"));
        var name = Path.GetFileName(englishFile);
        return english
            .Keys.Union(russian.Keys)
            .Where(key => !AreEquivalent(english.GetValueOrDefault(key), russian.GetValueOrDefault(key)))
            .Select(key => $"{name}: {key}");
    }

    private static bool AreEquivalent(string? english, string? russian) =>
        !string.IsNullOrWhiteSpace(english)
        && !string.IsNullOrWhiteSpace(russian)
        && Placeholders(english).SequenceEqual(Placeholders(russian));

    private static IEnumerable<string> Placeholders(string text) =>
        Placeholder().Matches(text).Select(match => match.Value).Distinct().Order(StringComparer.Ordinal);

    private static bool IsDefined(TextUse use) =>
        use.Key is not null
        && Directory
            .EnumerateFiles(Path.GetDirectoryName(use.File)!, EnglishFiles)
            .Any(file => Texts(file).ContainsKey(use.Key));

    private static async Task<IEnumerable<TextUse>> FindUses(string file)
    {
        var code = await File.ReadAllTextAsync(file);
        return Use().Matches(code).Select(match => new TextUse(file, KeyOf(match)));
    }

    // Null when the key is not a literal: the test cannot check it.
    private static string? KeyOf(Match match) => match.Groups["key"].Success ? match.Groups["key"].Value : null;

    private static Dictionary<string, string> Texts(string file) =>
        XDocument
            .Load(file)
            .Root!.Elements("data")
            .ToDictionary(data => data.Attribute("name")!.Value, data => data.Element("value")!.Value);

    private static List<string> Files(string pattern) =>
        [
            .. Directory
                .EnumerateFiles(_panel, pattern, SearchOption.AllDirectories)
                .Where(file => !BuildOutput().IsMatch(file)),
        ];

    private static string SourceFolder()
    {
        var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Brushka.slnx")))
            folder = folder.Parent;

        return folder.ShouldNotBeNull().FullName;
    }

    [GeneratedRegex("""\bText\[(?:"(?<key>[^"{]+)"\s*[\],])?""")]
    private static partial Regex Use();

    [GeneratedRegex(@"\{\d+[^}]*\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"[\\/](?:bin|obj)[\\/]")]
    private static partial Regex BuildOutput();

    private sealed record TextUse(string File, string? Key);
}
