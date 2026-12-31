using Brushka.Web.Panel.Session;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Brushka.Web.Panel.UnitTests.Shell;

[SetUICulture("en")]
public sealed class SessionGateTests
{
    private const string Address = "/devices?code=AB%26CD";

    private static readonly Dictionary<string, SessionStatus> _statuses = new()
    {
        ["Loading"] = new SessionStarting(),
        ["Welcome to Brushka"] = new SignedOut(),
        ["Your session has ended, sign in again."] = new SessionEnded(),
        ["Service not available"] = new ServiceUnavailable(),
        ["The list of your devices will appear here soon."] = new SignedIn("Anna"),
    };

    private PanelContext _context;

    [SetUp]
    public void CreateContext() => _context = new PanelContext();

    [TearDown]
    public async Task DisposeContext() => await _context.DisposeAsync();

    [TestCase("Loading", "Loading")]
    [TestCase("Welcome to Brushka", "Welcome to Brushka")]
    [TestCase("Your session has ended, sign in again.", "Welcome to Brushka")]
    [TestCase("Service not available", "Brushka")]
    [TestCase("The list of your devices will appear here soon.", "Devices")]
    public void Render_ShowsOnePage_WhenStatusIsKnown(string text, string heading)
    {
        // Act
        var app = _context.Open(Address, _statuses[text]);

        // Assert
        var main = app.Find("main");
        main.TextContent.ShouldContain(text);
        main.QuerySelectorAll("h1").ShouldHaveSingleItem().TextContent.ShouldBe(heading);
        app.FindAll("footer a").ShouldHaveSingleItem().TextContent.ShouldBe("Source code");
    }

    [Test]
    public void Render_ShowsParentControls_WhenParentIsSignedIn()
    {
        // Act
        var app = _context.Open(Address, new SignedIn("Anna"));

        // Assert
        app.FindAll("nav").ShouldHaveSingleItem();
        app.FindAll("form").ShouldHaveSingleItem();
        app.Find("header").TextContent.ShouldContain("Anna");
    }

    [TestCase("Loading")]
    [TestCase("Welcome to Brushka")]
    [TestCase("Your session has ended, sign in again.")]
    [TestCase("Service not available")]
    public void Render_HidesParentControls_WhenNobodyIsSignedIn(string text)
    {
        // Act
        var app = _context.Open(Address, _statuses[text]);

        // Assert
        app.FindAll("nav").ShouldBeEmpty();
        app.FindAll("form").ShouldBeEmpty();
    }

    [Test]
    public void Render_StartsSession_WhenPanelOpens()
    {
        // Act
        _context.Open("/", new SessionStarting());

        // Assert
        _context.Starter.Received(1).Start(Arg.Any<CancellationToken>());
    }

    [Test]
    public void Render_StartsSession_WhenPageLanguageCannotBeSet()
    {
        // Arrange
        _context
            .JSInterop.SetupVoid("document.documentElement.setAttribute", _ => true)
            .SetException(new JSException("No document."));

        // Act
        _context.Open("/", new SessionStarting());

        // Assert
        _context.Starter.Received(1).Start(Arg.Any<CancellationToken>());
    }

    [Test]
    public void Render_NavigatesNowhere_WhenStatusChanges()
    {
        // Arrange
        var app = _context.Open(Address, new SessionStarting());
        var visited = _context.Navigation.History.Count;

        // Act
        foreach (var status in _statuses.Values)
            _context.SessionWriter.Set(status);
        _context.SessionWriter.Set(new SessionEnded());

        // Assert
        app.Find("main").TextContent.ShouldContain("Your session has ended");
        _context.Navigation.History.Count.ShouldBe(visited);
        _context.Navigation.Uri.ShouldEndWith(Address);
        _context.SignInPages.ReceivedCalls().ShouldBeEmpty();
    }

    [Test]
    public async Task Dispose_StopsListening_WhenGateIsRemoved()
    {
        // Arrange
        var session = Substitute.For<ISessionState>();
        session.Status.Returns(new SessionStarting());
        _context.Services.AddSingleton(session);
        _context.Render<App>();

        // Act
        await _context.DisposeComponentsAsync();

        // Assert
        session.Received(1).Changed -= Arg.Any<EventHandler>();
    }
}
