using System.Buffers;

namespace Brushka.Windows.Agent.About;

internal sealed record BuildInfo(string Version, string? Commit, Uri SourceUrl)
{
    private const int CommitLength = 40;

    private static readonly SearchValues<char> _commitCharacters = SearchValues.Create("0123456789abcdef");

    // The .NET SDK writes <version>+<commit> into the informational version.
    public static BuildInfo Parse(string informationalVersion, string repositoryUrl)
    {
        var parts = informationalVersion.Split('+', 2);
        var commit = parts is [_, var suffix] && IsCommit(suffix) ? suffix : null;
        var source = commit is null ? repositoryUrl : $"{repositoryUrl}/tree/{commit}";
        return new BuildInfo(parts[0], commit, new Uri(source));
    }

    private static bool IsCommit(string text) =>
        text.Length == CommitLength && !text.AsSpan().ContainsAnyExcept(_commitCharacters);
}
