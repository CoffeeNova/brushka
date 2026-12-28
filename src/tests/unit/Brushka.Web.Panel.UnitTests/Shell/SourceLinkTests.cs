using Brushka.Web.Panel.Shell;

namespace Brushka.Web.Panel.UnitTests.Shell;

public sealed class SourceLinkTests
{
    private const string Repository = "https://example.test/source";
    private const string Commit = "0123456789abcdef0123456789abcdef01234567";

    [Test]
    public void Create_LinksCommit_WhenVersionHasOne()
    {
        // Act
        var link = SourceLink.Create($"1.0.0+{Commit}", Repository);

        // Assert
        link.ShouldBe(new Uri($"{Repository}/tree/{Commit}"));
    }

    [TestCase(null)]
    [TestCase("1.0.0")]
    [TestCase("1.0.0+0123")]
    [TestCase("1.0.0+g123456789abcdef0123456789abcdef01234567")]
    public void Create_LinksRepository_WhenCommitIsMissingOrMalformed(string? version)
    {
        // Act
        var link = SourceLink.Create(version, Repository);

        // Assert
        link.ShouldBe(new Uri(Repository));
    }
}
