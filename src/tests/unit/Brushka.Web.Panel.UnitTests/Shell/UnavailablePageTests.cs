using Brushka.Web.Panel.Session;
using Bunit;

namespace Brushka.Web.Panel.UnitTests.Shell;

[SetUICulture("en")]
public sealed class UnavailablePageTests
{
    private PanelContext _context;

    [SetUp]
    public void CreateContext() => _context = new PanelContext();

    [TearDown]
    public async Task DisposeContext() => await _context.DisposeAsync();

    [Test]
    public void TryAgain_StartsSession_WhenClicked()
    {
        // Arrange
        var app = _context.Open("/", new ServiceUnavailable());
        _context.Starter.ClearReceivedCalls();

        // Act
        app.Find("main button").Click();

        // Assert
        _context.Starter.Received(1).Start(Arg.Any<CancellationToken>());
    }

    [Test]
    public void Render_SaysThatRulesStillApply_WhenServiceIsUnavailable()
    {
        // Act
        var app = _context.Open("/", new ServiceUnavailable());

        // Assert
        app.Find("main").TextContent.ShouldContain("The devices keep following the rules.");
    }
}
