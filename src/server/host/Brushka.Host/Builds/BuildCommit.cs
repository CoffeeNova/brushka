using System.Buffers;

namespace Brushka.Host.Builds;

internal static class BuildCommit
{
    private const int Length = 40;

    private static readonly SearchValues<char> _characters = SearchValues.Create("0123456789abcdef");

    // The .NET SDK writes <version>+<commit> into the informational version.
    public static string? Parse(string? informationalVersion) =>
        informationalVersion?.Split('+', 2) is [_, var commit] && IsCommit(commit) ? commit : null;

    private static bool IsCommit(string text) => text.Length == Length && !text.AsSpan().ContainsAnyExcept(_characters);
}
