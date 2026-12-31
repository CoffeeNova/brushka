using Brushka.E2ETests.Support.Stack;
using Brushka.Web.E2ETests.Browsing;
using Microsoft.Playwright;
using NUnit.Framework.Interfaces;

namespace Brushka.Web.E2ETests.Scenarios;

public abstract class PanelTest
{
    private readonly List<PanelBrowser> _browsers = [];

    [SetUp]
    public void SetUp() => PanelStack.Require();

    [TearDown]
    public async Task TearDown()
    {
        List<PanelBrowser> browsers = [.. _browsers];
        _browsers.Clear();
        var isFailed = TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed;
        try
        {
            foreach (var browser in browsers)
                await browser.SaveEvidence(isFailed ? TestOutcome.Failed : TestOutcome.Passed);
        }
        finally
        {
            await Cleanup.DisposeAll(browsers);
        }
    }

    private protected async Task<PanelBrowser> NewBrowser(BrowserNewContextOptions? options = null)
    {
        var browser = await PanelBrowser.Open(PanelStack.Browser, PanelStack.Pacer, NewEvidence(), options);
        Adopt(browser);
        return browser;
    }

    private protected async Task<PanelBrowser> NewProfileBrowser(string profileFolder)
    {
        var chromium = PanelStack.Playwright.Chromium;
        var browser = await PanelBrowser.OpenProfile(chromium, profileFolder, PanelStack.Pacer, NewEvidence());
        Adopt(browser);
        return browser;
    }

    private protected void Adopt(PanelBrowser browser) => _browsers.Add(browser);

    private protected static async Task AssertNoMessage(PanelBrowser browser)
    {
        var messages = await browser.Panel.Message.CountAsync();
        messages.ShouldBe(0);
    }

    private static FailureEvidence NewEvidence() => FailureEvidence.Of(TestContext.CurrentContext.Test.Name);
}
