namespace Brushka.E2ETests.Support.Stack;

internal enum StackDecision
{
    Run,
    Skip,
    Fail,
}

// Decide is separate from Apply because Assert.Fail also fails a test that catches its exception.
internal static class StackRequirement
{
    private const string OptInVariable = "E2E_RUN";

    // A run writes into the dev database and stops the shared provider, so a running stack alone must not start it.
    public static string? FindMissingOptIn() => FindMissingOptIn(Environment.GetEnvironmentVariable(OptInVariable));

    public static string? FindMissingOptIn(string? value) =>
        value == "true" ? null : $"The scenarios run only with {OptInVariable}=true.";

    public static void Require(string? unavailableReason)
    {
        if (unavailableReason is not null)
            Apply(Decide(unavailableReason, Environment.GetEnvironmentVariable("GITHUB_ACTIONS")), unavailableReason);
    }

    public static void Apply(StackDecision decision, string reason)
    {
        if (decision == StackDecision.Fail)
            Assert.Fail(reason);
        if (decision == StackDecision.Skip)
            Assert.Inconclusive(reason);
    }

    public static StackDecision Decide(string? unavailableReason, string? gitHubActions)
    {
        if (unavailableReason is null)
            return StackDecision.Run;
        return gitHubActions == "true" ? StackDecision.Fail : StackDecision.Skip;
    }
}
