using System.Text.RegularExpressions;
using System.Xml.Linq;
using Brushka.Shared.Theming.UnitTests;

namespace Brushka.Web.Panel.UnitTests.Texts;

public sealed partial class TextFileTests
{
    private const string EnglishFiles = "*Text.resx";
    private const string RussianFiles = "*Text.ru.resx";

    private static readonly string _panel = SourcePaths.Combine("web/panel/Brushka.Web.Panel");

    // "File: Key" of each text that is useless without the name of a platform.
    private static readonly string[] _platformTexts =
    [
        "DevicesText.resx: InstallTurnOn",
        "DevicesText.resx: EnterCode",
        "DevicesText.resx: CodeFromLink",
        "DevicesText.resx: NameHint",
        "DevicesText.ru.resx: InstallTurnOn",
        "DevicesText.ru.resx: EnterCode",
        "DevicesText.ru.resx: CodeFromLink",
        "DevicesText.ru.resx: NameHint",
    ];

    [Test]
    public async Task RussianFiles_MatchEnglish_WhenTextsAreCompared()
    {
        // Act
        var files = Files(EnglishFiles);
        List<string> problems = [];
        foreach (var file in files)
            problems.AddRange(await Differences(file));

        // Assert
        files.ShouldNotBeEmpty();
        problems.ShouldBeEmpty();
    }

    [Test]
    public async Task UsedKeys_ExistInTheirFolder_WhenCodeIsScanned()
    {
        // Act
        var keys = await KeysByFolder();
        List<TextUse> uses = [];
        foreach (var file in Files("*.razor").Concat(Files("*.cs")))
            uses.AddRange(await FindUses(file));

        // Assert
        uses.ShouldNotBeEmpty();
        uses.Where(use => !IsDefined(use, keys)).ShouldBeEmpty();
    }

    [Test]
    public async Task TextFiles_NameNoPlatform_WhenTheyAreScanned()
    {
        // Act
        var files = Files(EnglishFiles).Concat(Files(RussianFiles)).ToList();
        List<string> named = [];
        foreach (var file in files)
            named.AddRange(await FindPlatforms(file));

        // Assert
        files.ShouldNotBeEmpty();
        named.Except(_platformTexts).ShouldBeEmpty();
    }

    private static async Task<IEnumerable<string>> FindPlatforms(string file)
    {
        var texts = await Texts(file);
        return texts
            .Where(text => Platform().IsMatch(text.Value))
            .Select(text => $"{Path.GetFileName(file)}: {text.Key}");
    }

    private static async Task<IEnumerable<string>> Differences(string englishFile)
    {
        var english = await Texts(englishFile);
        var russian = await Texts(Path.ChangeExtension(englishFile, ".ru.resx"));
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

    private static async Task<ILookup<string, string>> KeysByFolder()
    {
        List<(string Folder, string Key)> keys = [];
        foreach (var file in Files(EnglishFiles))
        {
            var texts = await Texts(file);
            keys.AddRange(texts.Keys.Select(key => (Path.GetDirectoryName(file)!, key)));
        }

        return keys.ToLookup(entry => entry.Folder, entry => entry.Key);
    }

    private static bool IsDefined(TextUse use, ILookup<string, string> keys) =>
        use.Key is not null && keys[Path.GetDirectoryName(use.File)!].Contains(use.Key);

    private static async Task<IEnumerable<TextUse>> FindUses(string file)
    {
        var code = await File.ReadAllTextAsync(file);
        return Use().Matches(code).Select(match => new TextUse(file, KeyOf(match)));
    }

    // Null when the key is not a literal: the test cannot check it.
    private static string? KeyOf(Match match) => match.Groups["key"].Success ? match.Groups["key"].Value : null;

    private static async Task<Dictionary<string, string>> Texts(string file)
    {
        await using var stream = File.OpenRead(file);
        var document = await XDocument.LoadAsync(stream, LoadOptions.None, CancellationToken.None);
        return document
            .Root!.Elements("data")
            .ToDictionary(data => data.Attribute("name")!.Value, data => data.Element("value")!.Value);
    }

    private static List<string> Files(string pattern) =>
        [
            .. Directory
                .EnumerateFiles(_panel, pattern, SearchOption.AllDirectories)
                .Where(file => !BuildOutput().IsMatch(file)),
        ];

    [GeneratedRegex("""\bText\[(?:"(?<key>[^"{]+)"\s*[\],])?""")]
    private static partial Regex Use();

    [GeneratedRegex(@"\b(?:PCs?|computers?|Windows|ПК)\b|компьютер", RegexOptions.IgnoreCase)]
    private static partial Regex Platform();

    [GeneratedRegex(@"\{\d+[^}]*\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"[\\/](?:bin|obj)[\\/]")]
    private static partial Regex BuildOutput();

    private sealed record TextUse(string File, string? Key);
}
