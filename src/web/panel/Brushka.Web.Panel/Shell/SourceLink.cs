using System.Buffers;
using System.Reflection;

namespace Brushka.Web.Panel.Shell;

internal static class SourceLink
{
    private const string RepositoryKey = "RepositoryUrl";
    private const int CommitLength = 40;

    private static readonly SearchValues<char> _commitCharacters = SearchValues.Create("0123456789abcdef");

    public static Uri OfPanel()
    {
        var panel = typeof(SourceLink).Assembly;
        var version = panel.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        var repository = panel
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(metadata => metadata.Key == RepositoryKey)
            .Value;
        return Create(version, repository!);
    }

    // The .NET SDK writes <version>+<commit> into the informational version.
    public static Uri Create(string? informationalVersion, string repositoryUrl) =>
        informationalVersion?.Split('+', 2) is [_, var commit] && IsCommit(commit)
            ? new Uri($"{repositoryUrl}/tree/{commit}")
            : new Uri(repositoryUrl);

    private static bool IsCommit(string text) =>
        text.Length == CommitLength && !text.AsSpan().ContainsAnyExcept(_commitCharacters);
}
