using Brushka.E2ETests.Support.Stack;

namespace Brushka.Web.E2ETests.Scenarios;

internal static class SourceCommit
{
    private const string Variable = "SOURCE_COMMIT";
    private const int Length = 40;

    public static string Require()
    {
        var commit = Environment.GetEnvironmentVariable(Variable);
        var decision = Decide(commit, Environment.GetEnvironmentVariable("GITHUB_ACTIONS"));
        StackRequirement.Apply(decision, $"{Variable} must be the full commit that the image was built with.");
        return commit!;
    }

    public static StackDecision Decide(string? commit, string? gitHubActions)
    {
        if (commit is { Length: Length } && commit.All(char.IsAsciiHexDigitLower))
            return StackDecision.Run;
        return gitHubActions == "true" ? StackDecision.Fail : StackDecision.Skip;
    }
}
