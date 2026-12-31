using Brushka.Web.E2ETests.Scenarios;

namespace Brushka.Web.E2ETests.Checks;

public sealed class SourceCommitTests
{
    // A public test method cannot take the internal enum, so the expected decision is text.
    [TestCase("0123456789abcdef0123456789abcdef01234567", null, "Run")]
    [TestCase("0123456789abcdef0123456789abcdef01234567", "true", "Run")]
    [TestCase(null, null, "Skip")]
    [TestCase("", "false", "Skip")]
    [TestCase(null, "true", "Fail")]
    [TestCase("0123456", null, "Skip")]
    [TestCase("0123456", "true", "Fail")]
    [TestCase("0123456789ABCDEF0123456789ABCDEF01234567", "true", "Fail")]
    public void Decide_ReturnsExpected_WhenCommitIsGiven(string? commit, string? gitHubActions, string expected)
    {
        // Act
        var decision = SourceCommit.Decide(commit, gitHubActions);

        // Assert
        decision.ToString().ShouldBe(expected);
    }
}
