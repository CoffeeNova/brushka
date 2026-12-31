using Brushka.Web.E2ETests.Browsing;

namespace Brushka.Web.E2ETests.Checks;

public sealed class PanelReplyTests
{
    [Test]
    public void ToString_ShowsStatusWithoutContent_WhenContentHoldsEmail()
    {
        // Arrange
        var reply = new PanelReply(502, "parent@example.com");

        // Act
        var text = reply.ToString();

        // Assert
        text.ShouldBe("PanelReply 502");
    }
}
