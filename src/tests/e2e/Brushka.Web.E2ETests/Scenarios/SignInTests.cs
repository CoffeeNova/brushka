using Brushka.Web.E2ETests.Browsing;
using Brushka.Web.E2ETests.Parents;
using Microsoft.Playwright;

namespace Brushka.Web.E2ETests.Scenarios;

public sealed class SignInTests : PanelTest
{
    private const string WelcomeTitle = "Welcome to Brushka";
    private const string RefusedSignIn = "/signin-oidc?error=access_denied";
    private const string FailedAddress = "/?signIn=failed";

    [Test]
    public async Task WEB_SIG_01_GetUser_Returns401_WhenSignedOut()
    {
        // Arrange
        var browser = await NewBrowser();
        await browser.Panel.Open("/");

        // Act
        var reply = await browser.Panel.Send(HttpMethod.Get, PanelPaths.User);

        // Assert
        reply.Status.ShouldBe(401);
    }

    [Test]
    public async Task WEB_SIG_01_OpenSection_ShowsWelcomePage_WhenSignedOut()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var browser = await NewBrowser();

        // Act
        await browser.Panel.Open(PanelPaths.Devices);

        // Assert
        await browser.Panel.WaitForHeading(WelcomeTitle);
        await browser.Panel.WaitForAddress(PanelPaths.Devices, cancellationToken);
    }

    [Test]
    public async Task WEB_SIG_01_SignIn_ReturnsToSection_WhenPasswordIsCorrect()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var parent = await PanelParent.SignUp(await NewBrowser(), PanelPaths.Family, cancellationToken);
        var browser = await NewBrowser();
        await browser.Panel.Open(PanelPaths.Devices);

        // Act
        await browser.Panel.PressSignIn();
        await parent.SignIn(browser, cancellationToken);

        // Assert
        await AssertSignedInAt(browser, PanelPaths.Devices, "Devices", cancellationToken);
        await AssertHostKnowsParent(browser);
        await AssertSessionCookies(browser);
        var hasTokenInScriptStorage = await HasTokenInScriptStorage(browser);
        hasTokenInScriptStorage.ShouldBeFalse();
    }

    [Test]
    public async Task WEB_SIG_05_CreateAccount_ReturnsToSection_WhenCodeIsEntered()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var parent = PanelParent.New();
        var browser = await NewBrowser();
        await browser.Panel.Open(PanelPaths.Rules);

        // Act
        await browser.Panel.PressCreateAccount();
        var isRegistered = await parent.TryRegister(browser, cancellationToken);
        isRegistered.ShouldBeTrue("Login V2 showed an error instead of the code page.");
        await parent.EnterEmailedCode(browser, cancellationToken);

        // Assert
        await AssertSignedInAt(browser, PanelPaths.Rules, "Rules", cancellationToken);
    }

    [Test]
    public async Task WEB_SIG_06_GoBack_ShowsWelcomePage_WhenSignInIsLeft()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var browser = await NewBrowser();
        await browser.Panel.Open("/");
        await browser.Panel.PressSignIn();
        await browser.Panel.WaitForProviderPage("/ui/v2/login/loginname", cancellationToken);

        // Act
        await browser.Panel.Page.GoBackAsync();

        // Assert
        await browser.Panel.WaitForAddress("/", cancellationToken);
        await browser.Panel.WaitForHeading(WelcomeTitle);
        await AssertNoMessage(browser);
    }

    [Test]
    public async Task WEB_SIG_06_ProviderRefusal_ShowsMessage_WhenSignInFails()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var browser = await NewBrowser();

        // Act
        await browser.Panel.Open(RefusedSignIn);

        // Assert
        await browser.Panel.WaitForAddress(FailedAddress, cancellationToken);
        await browser.Panel.WaitForHeading(WelcomeTitle);
        await browser.Panel.WaitForText("The sign-in did not work. Try again.");
    }

    [Test]
    public async Task WEB_SIG_06_SignIn_OpensFamily_WhenEarlierSignInFailed()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var parent = await PanelParent.SignUp(await NewBrowser(), PanelPaths.Rules, cancellationToken);
        var browser = await NewBrowser();
        await browser.Panel.Open(RefusedSignIn);
        await browser.Panel.WaitForAddress(FailedAddress, cancellationToken);

        // Act
        await browser.Panel.PressSignIn();
        await parent.SignIn(browser, cancellationToken);

        // Assert
        await browser.Panel.WaitForAddress(PanelPaths.Family, cancellationToken);
        await browser.Panel.WaitUntilSignedIn();
        await AssertNoMessage(browser);
    }

    private static async Task AssertSignedInAt(
        PanelBrowser browser,
        string path,
        string heading,
        CancellationToken cancellationToken
    )
    {
        await browser.Panel.WaitForAddress(path, cancellationToken);
        await browser.Panel.WaitForHeading(heading);
        await browser.Panel.WaitForParentName("E2E");
    }

    private static async Task AssertHostKnowsParent(PanelBrowser browser)
    {
        var user = await browser.Panel.Send(HttpMethod.Get, PanelPaths.User);
        user.Status.ShouldBe(200);
        var hasOnlyName = user.Content == """{"name":"E2E"}""";
        hasOnlyName.ShouldBeTrue("The panel host returned something else than the name.");
        var account = await browser.Panel.Send(HttpMethod.Post, PanelPaths.Parents);
        account.Status.ShouldBeInRange(200, 299);
    }

    private static async Task AssertSessionCookies(PanelBrowser browser)
    {
        var cookies = await browser.Panel.SessionCookies();
        SessionCookieChecks.AssertExpireInTwoWeeks(cookies);
        cookies
            .All(cookie => cookie.HttpOnly && cookie.Secure && cookie.SameSite == SameSiteAttribute.Strict)
            .ShouldBeTrue();
    }

    // The text of every JWT starts with "eyJ".
    private static Task<bool> HasTokenInScriptStorage(PanelBrowser browser) =>
        browser.Panel.Page.EvaluateAsync<bool>(
            """
            () => [document.cookie, ...Object.entries(localStorage).flat(), ...Object.entries(sessionStorage).flat()]
                .some(text => text.includes('__Host-Http-brushka') || text.includes('eyJ'))
            """
        );

    private static async Task AssertNoMessage(PanelBrowser browser)
    {
        var messages = await browser.Panel.Message.CountAsync();
        messages.ShouldBe(0);
    }
}
