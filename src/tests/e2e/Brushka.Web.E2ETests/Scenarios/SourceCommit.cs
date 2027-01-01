using Brushka.E2ETests.Support.Stack;

namespace Brushka.Web.E2ETests.Scenarios;

internal static class SourceCommit
{
    private const string Variable = "SOURCE_COMMIT";
    private const int Length = 40;

    public static string Require()
    {
        var commit = Environment.GetEnvironmentVariable(Variable);
        StackRequirement.Require(FindProblem(commit));
        return commit!;
    }

    public static string? FindProblem(string? commit) =>
        commit is { Length: Length } && commit.All(char.IsAsciiHexDigitLower)
            ? null
            : $"{Variable} must be the full commit that the image was built with.";
}
