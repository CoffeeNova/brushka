using System.Text.RegularExpressions;
using Brushka.E2ETests.Support.Stack;
using Brushka.Web.E2ETests.Browsing;
using Brushka.Web.E2ETests.Parents;

namespace Brushka.Web.E2ETests.Scenarios;

public sealed class SessionTests : PanelTest
{
    private static readonly PanelRequest[] _requests =
    [
        .. Enumerable
            .Range(0, 20)
            .Select(index =>
                index % 2 == 0
                    ? new PanelRequest(HttpMethod.Get, PanelPaths.User)
                    : new PanelRequest(HttpMethod.Post, PanelPaths.Parents)
            ),
    ];

    private readonly ProfileFolder _profile = new();

    // Not in the test: the teardown still needs the browser that uses the folder.
    [OneTimeTearDown]
    public void DeleteProfile() => _profile.Dispose();

    [Test]
    public async Task WEB_SIG_02_OpenPanel_KeepsSession_WhenBrowserRestarted()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var first = await NewProfileBrowser(_profile.Path);
        await PanelParent.SignUp(first, PanelPaths.Rules, cancellationToken);
        await first.DisposeAsync();
        var second = await NewProfileBrowser(_profile.Path);

        // Act
        await second.Panel.Open("/");

        // Assert
        var user = await second.Panel.Send(HttpMethod.Get, PanelPaths.User);
        user.Status.ShouldBe(200);
    }

    [Test]
    [CancelAfter(900_000)]
    public async Task WEB_SIG_03_SendTogether_KeepsSession_WhenRenewalIsDue()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var browser = await PanelStack.AgedSession.WaitUntilRenewalIsDue(cancellationToken);
        Adopt(browser);
        var cookieBefore = await ReadCookie(browser);
        var renewalsBefore = await CountTokenRequests(cancellationToken);

        // Act
        var first = await browser.Panel.SendTogether(_requests);
        var second = await browser.Panel.SendTogether(_requests);

        // Assert
        first.ShouldAllBe(reply => reply.Status >= 200 && reply.Status < 300);
        second.ShouldAllBe(reply => reply.Status >= 200 && reply.Status < 300);
        var isCookieChanged = await ReadCookie(browser) != cookieBefore;
        isCookieChanged.ShouldBeTrue();
        SessionCookieChecks.AssertExpireInTwoWeeks(await browser.Panel.SessionCookies());
        var renewalsAfter = await CountTokenRequests(cancellationToken);
        (renewalsAfter - renewalsBefore).ShouldBe(1);
    }

    [Test]
    public async Task WEB_SIG_07_OpenSection_ShowsWelcomePage_WhenSessionIsLost()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var browser = await NewBrowser();
        await PanelParent.SignUp(browser, PanelPaths.Unknown, cancellationToken);
        using var provider = new ProviderRequestWatch(browser.Panel.Page, PanelStack.Addresses.Authority);

        // Act
        await LoseSession(browser);

        // Assert
        await browser.Panel.WaitForHeading(PanelTitles.Welcome);
        await browser.Panel.WaitForAddress(PanelPaths.Family, cancellationToken);
        provider.HasRequest.ShouldBeFalse();
    }

    [Test]
    public async Task WEB_SIG_07_SignIn_ReturnsToSection_WhenSessionWasLost()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var browser = await NewBrowser();
        await PanelParent.SignUp(browser, PanelPaths.Unknown, cancellationToken);
        await LoseSession(browser);

        // Act
        await browser.Panel.PressSignIn();

        // Assert
        await browser.Panel.WaitForHeading(PanelTitles.CreateFamily);
        await browser.Panel.WaitForAddress(PanelPaths.Family, cancellationToken);
    }

    private static async Task LoseSession(PanelBrowser browser)
    {
        await browser.Panel.DeleteSessionCookies();
        await browser.Panel.OpenSection("Family");
        await browser.Panel.WaitForText("Your session has ended, sign in again.");
    }

    private static async Task<string> ReadCookie(PanelBrowser browser)
    {
        var cookies = await browser.Panel.SessionCookies();
        var values = cookies.OrderBy(cookie => cookie.Name, StringComparer.Ordinal).Select(cookie => cookie.Value);
        return string.Concat(values);
    }

    private static async Task<int> CountTokenRequests(CancellationToken cancellationToken)
    {
        var logs = await ComposeStack.ReadLogs("web", cancellationToken);
        return Regex.Count(logs, "Outbound POST /oauth/v2/token to .+ returned");
    }
}
