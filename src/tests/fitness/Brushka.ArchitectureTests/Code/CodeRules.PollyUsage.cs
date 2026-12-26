using System.Text.RegularExpressions;
using Brushka.ArchitectureTests.Graph;

namespace Brushka.ArchitectureTests.Code;

// ADR-0025, Package and licenses. The rule covers Windows and test projects, whose assemblies this project cannot load,
// so it reads the source files.
public static partial class CodeRules
{
    private static readonly string[] _pollyFolders =
    [
        "server/building-blocks/Brushka.BuildingBlocks.Infrastructure/Http/",
        "windows/Brushka.Windows.Infrastructure/Http/",
        "tests/unit/Brushka.BuildingBlocks.UnitTests/Http/",
        "tests/integration/Brushka.Windows.IntegrationTests/Http/",
        // Planted violations of this rule.
        "tests/fitness/Brushka.ArchitectureTests/",
    ];

    public static async Task<IReadOnlyList<Violation>> PollyUsageViolations(
        string sourceRoot,
        CancellationToken cancellationToken
    ) => PollyUsageViolations(await ReadSources(sourceRoot, sourceRoot, cancellationToken));

    public static IReadOnlyList<Violation> PollyUsageViolations(IEnumerable<(string Path, string Text)> files) =>
        [
            .. files
                .Where(file => !_pollyFolders.Any(folder => file.Path.StartsWith(folder, StringComparison.Ordinal)))
                .Where(file => PollyNamespace().IsMatch(CodeText(file.Text)))
                .Select(file => new Violation(file.Path, "uses Polly outside the HTTP client folders")),
        ];

    [GeneratedRegex(@"\bPolly\b")]
    private static partial Regex PollyNamespace();
}
