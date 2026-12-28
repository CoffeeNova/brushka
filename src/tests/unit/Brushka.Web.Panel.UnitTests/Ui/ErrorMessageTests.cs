using Brushka.Web.Panel.Ui;
using Bunit;

namespace Brushka.Web.Panel.UnitTests.Ui;

public sealed class ErrorMessageTests
{
    private BunitContext _context;

    [SetUp]
    public void CreateContext() => _context = new BunitContext();

    [TearDown]
    public async Task DisposeContext() => await _context.DisposeAsync();

    [Test]
    public void Render_ShowsTextsWithoutButton_WhenThereIsNoRetryLabel()
    {
        // Act
        var message = _context.Render<ErrorMessage>(parameters =>
            parameters.Add(error => error.Title, "Not saved").Add(error => error.Description, "The name is taken.")
        );

        // Assert
        message.Find("[role=alert]").TextContent.ShouldContain("Not saved");
        message.Find("[role=alert]").TextContent.ShouldContain("The name is taken.");
        message.FindAll("button").ShouldBeEmpty();
    }

    [Test]
    public void Retry_CallsBack_WhenClicked()
    {
        // Arrange
        var retries = 0;
        var message = _context.Render<ErrorMessage>(parameters =>
            parameters
                .Add(error => error.Title, "Not loaded")
                .Add(error => error.Description, "No connection.")
                .Add(error => error.RetryLabel, "Try again")
                .Add(error => error.OnRetry, () => retries++)
        );

        // Act
        message.Find("button").Click();

        // Assert
        retries.ShouldBe(1);
        message.Find("button").TextContent.ShouldBe("Try again");
    }
}
