using Brushka.Windows.Agent.Connection;

namespace Brushka.Windows.Agent.UnitTests.Connection;

public sealed class AgentArgumentsTests
{
    [Test]
    public void Parse_ReturnsPipeName_WhenArgumentsAreValid()
    {
        // Act
        var result = AgentArguments.Parse(["--pipe", "brushka-dev"]);

        // Assert
        result.Value.ShouldBe(new AgentArguments("brushka-dev"));
    }

    [Test]
    public void Parse_ReturnsReset_WhenOnlyResetArgumentIsGiven()
    {
        // Act
        var result = AgentArguments.Parse(["--reset-pairing"]);

        // Assert
        result.Value.ShouldBe(new ResetArguments());
    }

    [TestCase]
    [TestCase("--reset-pairing", "--pipe", "brushka-dev")]
    [TestCase("--pipe", "brushka-dev", "--reset-pairing")]
    [TestCase("--reset-pairing", "")]
    [TestCase("--pipe")]
    [TestCase("--pipe", "")]
    [TestCase("--pipe", "a", "b")]
    [TestCase("--other", "a")]
    public void Parse_ReturnsError_WhenArgumentsAreInvalid(params string[] args)
    {
        // Act
        var result = AgentArguments.Parse(args);

        // Assert
        result.Value.ShouldBeOfType<InvalidArgumentsError>();
    }
}
