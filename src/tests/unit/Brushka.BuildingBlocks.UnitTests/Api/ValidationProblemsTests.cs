using Brushka.BuildingBlocks.Api;

namespace Brushka.BuildingBlocks.UnitTests.Api;

public sealed class ValidationProblemsTests
{
    [Test]
    public void HasNullItem_ReturnsTrue_WhenOneItemIsNull()
    {
        // Act
        var found = ValidationProblems.HasNullItem<string>(["a", null]);

        // Assert
        found.ShouldBeTrue();
    }

    [Test]
    public void HasNullItem_ReturnsFalse_WhenEveryItemIsSet()
    {
        // Act
        var found = ValidationProblems.HasNullItem<string>(["a", "b"]);

        // Assert
        found.ShouldBeFalse();
    }
}
