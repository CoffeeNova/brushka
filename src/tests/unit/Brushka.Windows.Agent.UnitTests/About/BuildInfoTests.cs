using Brushka.Windows.Agent.About;

namespace Brushka.Windows.Agent.UnitTests.About;

public sealed class BuildInfoTests
{
    private const string Repository = "https://github.com/CoffeeNova/brushka";
    private const string Commit = "0123456789abcdef0123456789abcdef01234567";

    [Test]
    public void Parse_LinksToCommit_WhenVersionHasOne()
    {
        // Act
        var build = BuildInfo.Parse($"1.0.0+{Commit}", Repository);

        // Assert
        build.Version.ShouldBe("1.0.0");
        build.Commit.ShouldBe(Commit);
        build.SourceUrl.ShouldBe(new Uri($"{Repository}/tree/{Commit}"));
    }

    [TestCase("1.0.0")]
    [TestCase("1.0.0+local")]
    public void Parse_LinksToRepository_WhenVersionHasNoCommit(string version)
    {
        // Act
        var build = BuildInfo.Parse(version, Repository);

        // Assert
        build.Version.ShouldBe("1.0.0");
        build.Commit.ShouldBeNull();
        build.SourceUrl.ShouldBe(new Uri(Repository));
    }
}
