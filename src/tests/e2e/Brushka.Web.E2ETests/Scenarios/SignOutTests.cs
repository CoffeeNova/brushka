using Brushka.Web.E2ETests.Browsing;
using Brushka.Web.E2ETests.Parents;

namespace Brushka.Web.E2ETests.Scenarios;

public sealed class SignOutTests : PanelTest
{
    [Test]
    public async Task WEB_SIG_04_SignOut_EndsSession_WhenSignedIn()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var browser = await NewBrowser();
        await PanelParent.SignUp(browser, PanelPaths.Family, cancellationToken);

        // Act
        await SignOut(browser, cancellationToken);

        // Assert
        var messages = await browser.Panel.Message.CountAsync();
        messages.ShouldBe(0);
        var cookies = await browser.Panel.SessionCookies();
        cookies.Count.ShouldBe(0);
        var user = await browser.Panel.Send(HttpMethod.Get, PanelPaths.User);
        user.Status.ShouldBe(401);
    }

    [Test]
    public async Task WEB_SIG_04_SignIn_AsksForPassword_WhenParentSignedOut()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var browser = await NewBrowser();
        var parent = await PanelParent.SignUp(browser, PanelPaths.Family, cancellationToken);
        await SignOut(browser, cancellationToken);

        // Act
        await browser.Panel.PressSignIn();
        await browser.Panel.WaitForProviderPage("/ui/v2/login/accounts", cancellationToken);
        await browser.Login.ChooseAccount(parent.Email, cancellationToken);

        // Assert
        var state = await browser.Login.ReadState(cancellationToken);
        state.Path.ShouldBe("/ui/v2/login/password");
    }

    private static async Task SignOut(PanelBrowser browser, CancellationToken cancellationToken)
    {
        await browser.Panel.PressSignOut();
        await browser.Panel.WaitForAddress("/", cancellationToken);
        await browser.Panel.WaitForHeading("Welcome to Brushka");
    }
}
