using Brushka.Web.E2ETests.Browsing;
using Brushka.Web.E2ETests.Parents;

namespace Brushka.Web.E2ETests.Scenarios;

public sealed class ApiOutageTests : PanelTest
{
    private const int TimeoutMilliseconds = 300_000;
    private const string UnavailableTitle = "Service not available";

    [Test]
    [CancelAfter(TimeoutMilliseconds)]
    public async Task WEB_SHL_04_OpenSection_ShowsUnavailablePage_WhenApiIsStopped()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var browser = await NewBrowser();
        await PanelParent.SignUp(browser, PanelPaths.Rules, cancellationToken);
        using var provider = new ProviderRequestWatch(browser.Panel.Page, PanelStack.Addresses.Authority);
        await using var outage = await PanelStack.StopApi();

        // Act
        await browser.Panel.Open(PanelPaths.Devices);

        // Assert
        await browser.Panel.WaitForText(UnavailableTitle);
        await browser.Panel.WaitForText("The devices keep following the rules.");
        await browser.Panel.WaitForAddress(PanelPaths.Devices, cancellationToken);
        provider.HasRequest.ShouldBeFalse();
    }

    [Test]
    [CancelAfter(TimeoutMilliseconds)]
    public async Task WEB_SHL_04_TryAgain_ShowsSection_WhenApiRunsAgain()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var browser = await NewBrowser();
        await PanelParent.SignUp(browser, PanelPaths.Rules, cancellationToken);
        using var provider = new ProviderRequestWatch(browser.Panel.Page, PanelStack.Addresses.Authority);
        await using var outage = await PanelStack.StopApi();
        await browser.Panel.Open(PanelPaths.Devices);
        await browser.Panel.WaitForText(UnavailableTitle);
        await outage.End();

        // Act
        await browser.Panel.PressTryAgain();

        // Assert
        await browser.Panel.WaitForHeading("Devices");
        provider.HasRequest.ShouldBeFalse();
    }
}
