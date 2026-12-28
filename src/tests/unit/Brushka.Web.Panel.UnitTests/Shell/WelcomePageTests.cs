using Brushka.Web.Panel.Session;
using Bunit;

namespace Brushka.Web.Panel.UnitTests.Shell;

[SetUICulture("en")]
public sealed class WelcomePageTests
{
    private PanelContext _context;

    [SetUp]
    public void CreateContext() => _context = new PanelContext();

    [TearDown]
    public async Task DisposeContext() => await _context.DisposeAsync();

    [Test]
    public void SignIn_OpensSignInPage_WhenClicked()
    {
        // Arrange
        var app = _context.Open("/", new SignedOut());

        // Act
        app.FindAll("main button").Single(button => button.TextContent == "Sign in").Click();

        // Assert
        _context.SignInPages.Received(1).OpenSignIn();
        _context.SignInPages.DidNotReceive().OpenRegistration();
    }

    [Test]
    public void CreateAccount_OpensRegistration_WhenClicked()
    {
        // Arrange
        var app = _context.Open("/", new SignedOut());

        // Act
        app.FindAll("main button").Single(button => button.TextContent == "Create account").Click();

        // Assert
        _context.SignInPages.Received(1).OpenRegistration();
        _context.SignInPages.DidNotReceive().OpenSignIn();
    }

    [TestCase("/?signIn=failed", "The sign-in did not work.")]
    [TestCase("/?signOut=incomplete", "the sign-in page may still remember you")]
    public void Render_ShowsAlert_WhenHostReportsFailure(string address, string text)
    {
        // Act
        var app = _context.Open(address, new SignedOut());

        // Assert
        app.FindAll("[role=alert]").ShouldHaveSingleItem().TextContent.ShouldContain(text);
    }

    [Test]
    public void Render_ShowsStatus_WhenSessionEnded()
    {
        // Act
        var app = _context.Open("/family", new SessionEnded());

        // Assert
        app.FindAll("[role=status]").ShouldHaveSingleItem().TextContent.ShouldContain("Your session has ended");
    }

    [TestCase("/")]
    [TestCase("/?signIn=other")]
    [TestCase("/?signOut=other")]
    public void Render_ShowsNoMessage_WhenNothingIsReported(string address)
    {
        // Act
        var app = _context.Open(address, new SignedOut());

        // Assert
        app.FindAll("[role=alert], [role=status]").ShouldBeEmpty();
    }

    [Test]
    public void Render_ShowsFamily_WhenSignedInParentOpensFailureAddress()
    {
        // Act
        var app = _context.Open("/?signIn=failed", new SignedIn("Anna"));

        // Assert
        app.FindAll("[role=alert], [role=status]").ShouldBeEmpty();
        _context.Navigation.Uri.ShouldEndWith("/family");
    }
}
