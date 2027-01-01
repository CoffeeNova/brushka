using Brushka.E2ETests.Support.Login;
using Brushka.Web.E2ETests.Browsing;
using Brushka.Web.E2ETests.Scenarios;

namespace Brushka.Web.E2ETests.Parents;

internal sealed record PanelParent(string Email)
{
    public override string ToString() => nameof(PanelParent);

    public static PanelParent New() => new(TestAccounts.NewEmail());

    // Leaves the browser signed in at the path.
    public static async Task<PanelParent> SignUp(PanelBrowser browser, string path, CancellationToken cancellationToken)
    {
        var parent = New();
        await browser.Panel.Open(path);
        await browser.Panel.PressCreateAccount();
        if (!await parent.TryRegister(browser, cancellationToken))
        {
            await browser.Panel.Open(path);
            await browser.Panel.PressSignIn();
            await browser.Login.SignInUnverified(parent.Email, TestAccounts.Password, cancellationToken);
        }
        await parent.EnterEmailedCode(browser, cancellationToken);
        await browser.Panel.WaitForAddress(path, cancellationToken);
        await browser.Panel.WaitUntilSignedIn();
        return parent;
    }

    // Continues on the provider's page.
    public async Task SignIn(PanelBrowser browser, CancellationToken cancellationToken)
    {
        await browser.Login.EnterLoginName(Email, cancellationToken);
        await browser.Login.SubmitPassword(TestAccounts.Password, cancellationToken);
    }

    public Task<bool> TryRegister(PanelBrowser browser, CancellationToken cancellationToken) =>
        browser.Login.TryFillRegistration(Email, TestAccounts.Password, LoginV2.DefaultFirstName, cancellationToken);

    public Task EnterEmailedCode(PanelBrowser browser, CancellationToken cancellationToken) =>
        browser.Login.EnterEmailedCode(PanelStack.Mail, Email, cancellationToken);
}
