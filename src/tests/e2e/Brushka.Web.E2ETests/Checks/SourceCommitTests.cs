using Brushka.Web.E2ETests.Scenarios;

namespace Brushka.Web.E2ETests.Checks;

public sealed class SourceCommitTests
{
    [Test]
    public void FindProblem_ReturnsNull_WhenCommitIsFull()
    {
        // Act
        var problem = SourceCommit.FindProblem("0123456789abcdef0123456789abcdef01234567");

        // Assert
        problem.ShouldBeNull();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("0123456")]
    [TestCase("0123456789ABCDEF0123456789ABCDEF01234567")]
    public void FindProblem_NamesVariable_WhenCommitIsNotFull(string? commit)
    {
        // Act
        var problem = SourceCommit.FindProblem(commit);

        // Assert
        problem.ShouldNotBeNull().ShouldContain("SOURCE_COMMIT");
    }
}
