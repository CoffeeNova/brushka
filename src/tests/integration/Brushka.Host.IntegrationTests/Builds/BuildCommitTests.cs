using Brushka.Host.Builds;

namespace Brushka.Host.IntegrationTests.Builds;

public sealed class BuildCommitTests
{
    private const string Commit = "0123456789abcdef0123456789abcdef01234567";

    [Test]
    public void Parse_ReturnsCommit_WhenVersionHasOne()
    {
        // Act
        var commit = BuildCommit.Parse($"1.0.0+{Commit}");

        // Assert
        commit.ShouldBe(Commit);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("1.0.0")]
    [TestCase("1.0.0+")]
    [TestCase("1.0.0+0123456789abcdef0123456789abcdef0123456")]
    [TestCase("1.0.0+0123456789abcdef0123456789abcdef012345678")]
    [TestCase("1.0.0+0123456789ABCDEF0123456789ABCDEF01234567")]
    [TestCase("1.0.0+g123456789abcdef0123456789abcdef01234567")]
    public void Parse_ReturnsNull_WhenCommitIsMissingOrMalformed(string? version)
    {
        // Act
        var commit = BuildCommit.Parse(version);

        // Assert
        commit.ShouldBeNull();
    }
}
