namespace Brushka.Web.E2ETests.Scenarios;

public sealed class TemporaryFailureTests : PanelTest
{
    [Test]
    public async Task OpenPanel_Fails_ToProveTheEvidence()
    {
        var browser = await NewBrowser();
        await browser.Panel.Open("/");
        await browser.Panel.WaitForHeading("Welcome to Brushka");
        true.ShouldBeFalse("This failure is deliberate.");
    }
}
