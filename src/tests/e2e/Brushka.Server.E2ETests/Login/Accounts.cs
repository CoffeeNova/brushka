using Brushka.E2ETests.Support.Login;
using Brushka.E2ETests.Support.Mail;
using Brushka.Server.E2ETests.Oidc;
using Brushka.Server.E2ETests.Scenarios;

namespace Brushka.Server.E2ETests.Login;

internal static class Accounts
{
    public static async Task<string> CreateVerifiedParent(
        LoginV2 login,
        RedirectCapture redirects,
        CancellationToken cancellationToken
    )
    {
        var parent = await SignUp(login, redirects, LoginV2.DefaultFirstName, cancellationToken);
        return parent.Email;
    }

    public static async Task<SignedUpParent> SignUp(
        LoginV2 login,
        RedirectCapture redirects,
        string firstName,
        CancellationToken cancellationToken
    )
    {
        var email = TestAccounts.NewEmail();
        var request = await RegisterUnverified(login, email, TestAccounts.Password, firstName, cancellationToken);
        var message = await E2EStack.Mail.WaitForMessage(email, cancellationToken);
        await login.EnterCode(Mailpit.ExtractCode(message.Text), cancellationToken);
        var code = await redirects.WaitForCode(request.State, RedirectCapture.CodeTimeout, cancellationToken);
        var tokens = await E2EStack.Oidc.ExchangeCode(code, request, cancellationToken);
        return new SignedUpParent(email, tokens.AccessToken);
    }

    public static async Task<AuthorizationRequest> RegisterUnverified(
        LoginV2 login,
        string email,
        string password,
        string firstName,
        CancellationToken cancellationToken
    )
    {
        var request = E2EStack.Oidc.CreateAuthorization();
        await login.Navigate(request.Url, cancellationToken);
        return await login.TryRegister(email, password, firstName, cancellationToken)
            ? request
            : await SignInUnverified(login, email, password, cancellationToken);
    }

    // Login V2 creates the user, then tries for about 1.5 seconds to open a session. When the provider's read model
    // needs longer, it shows an error, but the user exists. A sign-in then leads to the same code page.
    private static async Task<AuthorizationRequest> SignInUnverified(
        LoginV2 login,
        string email,
        string password,
        CancellationToken cancellationToken
    )
    {
        var request = E2EStack.Oidc.CreateAuthorization();
        await login.Navigate(request.Url, cancellationToken);
        await login.EnterLoginName(email, cancellationToken);
        await login.SubmitPassword(password, cancellationToken);
        await login.WaitForCodePage(cancellationToken);
        return request;
    }
}
