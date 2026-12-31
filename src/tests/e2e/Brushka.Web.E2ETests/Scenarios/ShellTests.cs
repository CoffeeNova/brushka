using Brushka.Web.E2ETests.Browsing;
using Brushka.Web.E2ETests.Parents;
using Microsoft.Playwright;

namespace Brushka.Web.E2ETests.Scenarios;

public sealed class ShellTests : PanelTest
{
    private const int PhoneWidth = 360;
    private const int PhoneHeight = 800;
    private const string UnknownAddress = "/no-such-page";

    [TestCase("ru-RU", "ru", "Добро пожаловать в Brushka", "Войти")]
    [TestCase("en-US", "en", PanelTitles.Welcome, "Sign in")]
    [TestCase("fr-FR", "en", PanelTitles.Welcome, "Sign in")]
    public async Task WEB_SHL_01_OpenPanel_UsesBrowserLanguage_WhenSignedOut(
        string browserLanguage,
        string pageLanguage,
        string title,
        string signIn
    )
    {
        // Arrange
        var browser = await NewBrowser(new BrowserNewContextOptions { Locale = browserLanguage });

        // Act
        await browser.Panel.Open("/");

        // Assert
        await browser.Panel.WaitForHeading(title);
        await browser.Panel.WaitForButton(signIn);
        var language = await browser.Panel.Page.Locator("html").GetAttributeAsync("lang");
        language.ShouldBe(pageLanguage);
    }

    [Test]
    public async Task WEB_SHL_02_OpenStart_ShowsBottomNavigation_WhenWindowIsPhone()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var browser = await NewBrowser(Phone());
        await PanelParent.SignUp(browser, PanelPaths.Rules, cancellationToken);

        // Act
        await browser.Panel.Open("/");

        // Assert
        await browser.Panel.WaitForAddress(PanelPaths.Family, cancellationToken);
        await browser.Panel.WaitUntilSignedIn();
        var links = await browser.Panel.Navigation.GetByRole(AriaRole.Link).AllInnerTextsAsync();
        links.ShouldBe(["Family", "Devices", "Rules"]);
        var box = await BoxOf(browser.Panel.Navigation);
        box.Width.ShouldBe(PhoneWidth, 1);
        (box.Y + box.Height).ShouldBe(PhoneHeight, 1);
    }

    [Test]
    public async Task WEB_SHL_02_OpenSection_MarksOnlyItsLink_WhenNavigating()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var browser = await NewBrowser(Phone());
        await PanelParent.SignUp(browser, PanelPaths.Family, cancellationToken);
        await browser.Panel.WaitForHeading(PanelTitles.CreateFamily);
        var family = await ReadSection(browser);

        // Act
        var devices = await OpenSection(browser, "Devices", PanelPaths.Devices, cancellationToken);
        var rules = await OpenSection(browser, "Rules", PanelPaths.Rules, cancellationToken);

        // Assert
        family.MarkedLinks.ShouldBe(["Family"]);
        devices.MarkedLinks.ShouldBe(["Devices"]);
        rules.MarkedLinks.ShouldBe(["Rules"]);
        SectionView[] views = [family, devices, rules];
        views.ShouldAllBe(view => view.ScrollWidth <= view.ClientWidth);
    }

    [Test]
    public async Task WEB_SHL_02_OpenSection_ShowsSideNavigation_WhenWindowIsWide()
    {
        // Arrange
        var browser = await NewBrowser();
        await PanelParent.SignUp(browser, PanelPaths.Rules, TestContext.CurrentContext.CancellationToken);

        // Act
        await browser.Panel.Open(PanelPaths.Devices);

        // Assert
        await browser.Panel.WaitForHeading("Devices");
        var navigation = await BoxOf(browser.Panel.Navigation);
        var content = await BoxOf(browser.Panel.Page.GetByRole(AriaRole.Main));
        (navigation.X + navigation.Width).ShouldBeLessThanOrEqualTo(content.X);
    }

    [Test]
    public async Task WEB_SHL_03_OpenPanel_LinksToBuiltCommit_WhenSignedOut()
    {
        // Arrange
        var commit = SourceCommit.Require();
        var browser = await NewBrowser();

        // Act
        await browser.Panel.Open("/");

        // Assert
        await browser.Panel.WaitForHeading(PanelTitles.Welcome);
        var link = await browser.Panel.SourceLink.GetAttributeAsync("href");
        link.ShouldBe(AddressOf(commit));
    }

    [Test]
    public async Task WEB_SHL_03_OpenSection_LinksToBuiltCommit_WhenSignedIn()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var commit = SourceCommit.Require();
        var browser = await NewBrowser();
        await PanelParent.SignUp(browser, PanelPaths.Family, cancellationToken);
        var family = await ReadSection(browser);

        // Act
        var devices = await OpenSection(browser, "Devices", PanelPaths.Devices, cancellationToken);
        var rules = await OpenSection(browser, "Rules", PanelPaths.Rules, cancellationToken);

        // Assert
        SectionView[] views = [family, devices, rules];
        views.ShouldAllBe(view => view.SourceLink == AddressOf(commit));
    }

    [Test]
    public async Task WEB_SHL_05_OpenUnknownAddress_ShowsNotFoundPage_WhenSignedIn()
    {
        // Arrange
        var browser = await NewBrowser();
        await PanelParent.SignUp(browser, PanelPaths.Rules, TestContext.CurrentContext.CancellationToken);

        // Act
        await browser.Panel.Open(UnknownAddress);

        // Assert
        await browser.Panel.WaitForHeading("Page not found");
    }

    [Test]
    public async Task WEB_SHL_05_FollowStartLink_OpensFamily_WhenAddressIsUnknown()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var browser = await NewBrowser();
        await PanelParent.SignUp(browser, PanelPaths.Rules, cancellationToken);
        await browser.Panel.Open(UnknownAddress);

        // Act
        await browser.Panel.Page.GetByRole(AriaRole.Link, new() { Name = "Go to the start page" }).ClickAsync();

        // Assert
        await browser.Panel.WaitForAddress(PanelPaths.Family, cancellationToken);
    }

    private static BrowserNewContextOptions Phone() =>
        new()
        {
            ViewportSize = new ViewportSize { Width = PhoneWidth, Height = PhoneHeight },
        };

    private static string AddressOf(string commit) => $"https://github.com/CoffeeNova/brushka/tree/{commit}";

    private static async Task<SectionView> OpenSection(
        PanelBrowser browser,
        string name,
        string path,
        CancellationToken cancellationToken
    )
    {
        await browser.Panel.OpenSection(name);
        await browser.Panel.WaitForAddress(path, cancellationToken);
        await browser.Panel.WaitForHeading(name);
        return await ReadSection(browser);
    }

    private static async Task<SectionView> ReadSection(PanelBrowser browser)
    {
        var marked = await browser.Panel.Navigation.Locator("[aria-current=page]").AllInnerTextsAsync();
        var widths = await browser.Panel.Page.EvaluateAsync<int[]>(
            "() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]"
        );
        var link = await browser.Panel.SourceLink.GetAttributeAsync("href");
        return new SectionView(marked, widths[0], widths[1], link);
    }

    private static async Task<LocatorBoundingBoxResult> BoxOf(ILocator element)
    {
        var box = await element.BoundingBoxAsync();
        return box.ShouldNotBeNull();
    }

    private sealed record SectionView(
        IReadOnlyList<string> MarkedLinks,
        int ScrollWidth,
        int ClientWidth,
        string? SourceLink
    );
}
