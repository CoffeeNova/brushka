using Brushka.Windows.Application.Storage;

namespace Brushka.Windows.UnitTests.Storage;

public class DataRootDefectTextTests
{
    [TestCase(DataRootDefect.NotDirectory, "not a directory")]
    [TestCase(DataRootDefect.ReparsePoint, "reparse point")]
    [TestCase(DataRootDefect.ForeignOwner, "foreign owner")]
    [TestCase(DataRootDefect.PermissionsChanged, "permissions changed")]
    [TestCase(DataRootDefect.AccessDenied, "access denied")]
    public void Describe_ReturnsReason_WhenDefectIsKnown(DataRootDefect defect, string expected)
    {
        // Act
        var text = defect.Describe();

        // Assert
        text.ShouldBe(expected);
    }
}
