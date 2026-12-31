using Brushka.E2ETests.Support.Mail;
using Microsoft.Playwright;

namespace Brushka.E2ETests.Support.Login;

internal sealed class LoginV2
{
    internal const string DefaultFirstName = "E2E";

    private readonly IPage _page;
    private readonly PasswordPacer _pacer;
    private readonly ClientPageWatch _clientPage;
    private readonly TimeSpan _secondPostTimeout;

    public LoginV2(IPage page, PasswordPacer pacer, TimeSpan? secondPostTimeout = null)
    {
        _page = page;
        _pacer = pacer;
        _clientPage = new ClientPageWatch(page);
        _secondPostTimeout = secondPostTimeout ?? TimeSpan.FromSeconds(15);
    }

    public async Task Navigate(Uri url, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await _clientPage.WaitUntilSettled(cancellationToken);
        await Goto(url);
    }

    public async Task<LoginPageState> ReadState(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var error = _page.GetByTestId(TestIds.Error);
        string? errorText = null;
        if (await error.IsVisibleAsync())
        {
            errorText = await error.InnerTextAsync();
            errorText = errorText.Trim();
        }
        var ids = await VisibleTestIds(cancellationToken);
        return new LoginPageState(new Uri(_page.Url).AbsolutePath, errorText, ids);
    }

    public async Task ChooseAccount(string loginName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var account = _page.GetByText(loginName, new PageGetByTextOptions { Exact = true });
        await WaitUntilInteractive(account, "account");
        await Act("account", () => account.ClickAsync());
        await WaitForElement(TestIds.Password);
    }

    public async Task EnterLoginName(string email, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var loginName = _page.GetByTestId(TestIds.LoginName);
        await WaitUntilInteractive(loginName, TestIds.LoginName);
        await Fill(TestIds.LoginName, email);
        await Click(TestIds.Submit);
        await WaitForElement(TestIds.Password);
    }

    public async Task<IResponse> SubmitPassword(string password, CancellationToken cancellationToken)
    {
        await _pacer.WaitTurn(cancellationToken);
        return await Submit(password, cancellationToken);
    }

    public async Task<IResponse> SubmitPasswordUnpaced(string password, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return await Submit(password, cancellationToken);
    }

    public async Task SubmitRefusedPassword(string password, CancellationToken cancellationToken)
    {
        var response = await SubmitPassword(password, cancellationToken);
        response.Status.ShouldNotBe(429);
        var error = await ErrorText(cancellationToken);
        error.ShouldNotBeNullOrWhiteSpace();
    }

    public Task Register(string email, string password, CancellationToken cancellationToken) =>
        Register(email, password, DefaultFirstName, cancellationToken);

    public async Task Register(string email, string password, string firstName, CancellationToken cancellationToken)
    {
        if (!await TryRegister(email, password, firstName, cancellationToken))
            throw new InvalidOperationException("Login V2 showed an error instead of the code page.");
    }

    // False when Login V2 shows an error instead of the code page; the user can exist nevertheless.
    public async Task<bool> TryRegister(
        string email,
        string password,
        string firstName,
        CancellationToken cancellationToken
    )
    {
        await OpenRegistration(cancellationToken);
        return await TryFillRegistration(email, password, firstName, cancellationToken);
    }

    // For a browser that is already on the registration page.
    public async Task<bool> TryFillRegistration(
        string email,
        string password,
        string firstName,
        CancellationToken cancellationToken
    )
    {
        await SubmitRegistration(email, password, firstName, cancellationToken);
        var code = _page.GetByTestId(TestIds.Code);
        await WaitFor(code.Or(RegistrationError), cancellationToken);
        return await code.IsVisibleAsync();
    }

    public Task WaitForCodePage(CancellationToken cancellationToken) =>
        WaitFor(_page.GetByTestId(TestIds.Code), cancellationToken);

    // Login V2 creates the user, then tries for about 1.5 seconds to open a session. When the provider's read model
    // needs longer, it shows an error, but the user exists. A sign-in then leads to the same code page.
    public async Task SignInUnverified(string email, string password, CancellationToken cancellationToken)
    {
        await EnterLoginName(email, cancellationToken);
        await SubmitPassword(password, cancellationToken);
        await WaitForCodePage(cancellationToken);
    }

    public async Task EnterEmailedCode(Mailpit mail, string email, CancellationToken cancellationToken)
    {
        var message = await mail.WaitForMessage(email, cancellationToken);
        await EnterCode(Mailpit.ExtractCode(message.Text), cancellationToken);
    }

    public async Task<string> RegisterExpectingRefusal(
        string email,
        string password,
        CancellationToken cancellationToken
    )
    {
        await OpenRegistration(cancellationToken);
        await SubmitRegistration(email, password, DefaultFirstName, cancellationToken);
        await Act("registration error", () => RegistrationError.WaitForAsync());
        var text = await RegistrationError.InnerTextAsync();
        return text.Trim();
    }

    public async Task RequestPasswordReset(CancellationToken cancellationToken)
    {
        await PacedPost("reset-button", cancellationToken);
        await WaitForElement(TestIds.PasswordSet);
    }

    public async Task SetNewPassword(string code, string password, CancellationToken cancellationToken)
    {
        await FillNewPassword(code, password, cancellationToken);
        await Paced(() => SubmitNewPassword(cancellationToken), cancellationToken);
    }

    public async Task<bool> IsOnCodePage(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return await _page.GetByTestId(TestIds.Code).IsVisibleAsync();
    }

    public async Task EnterCode(string code, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await Fill(TestIds.Code, code);
        await Click(TestIds.Submit);
    }

    public async Task<string?> ErrorText(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var error = _page.GetByTestId(TestIds.Error);
        await Act(TestIds.Error, () => error.WaitForAsync());
        return await error.InnerTextAsync();
    }

    // Login V2's registration alert has neither a role nor a test ID, and the code page shows a hint with the same
    // markup, so the form is found by its password confirmation.
    private ILocator RegistrationError =>
        _page.Locator("form:has([data-testid='password-confirm-text-input']) > div.border > span");

    // A timeout names the page by path and test IDs only: its URL can hold an email and a code.
    private async Task WaitFor(ILocator codePage, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            await codePage.WaitForAsync();
        }
        catch (TimeoutException)
        {
            var state = await ReadState(cancellationToken);
            var ids = string.Join(", ", state.VisibleTestIds);
            throw new TimeoutException($"The code page did not appear. Page: {state.Path}, visible: {ids}.");
        }
    }

    private Task Fill(string testId, string value) => Act(testId, () => _page.GetByTestId(testId).FillAsync(value));

    private Task Click(string testId) => Act(testId, () => _page.GetByTestId(testId).ClickAsync());

    private Task WaitForElement(string testId) => Act(testId, () => _page.GetByTestId(testId).WaitForAsync());

    // Drops the exception of Playwright: its text holds typed passwords and codes, emails, and visited addresses, and
    // the CI log is public.
    private async Task Act(string element, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception) when (exception is TimeoutException or PlaywrightException)
        {
            var path = new Uri(_page.Url).AbsolutePath;
            var details = $"Element: {element}, page: {path}, error: {exception.GetType().Name}.";
            if (exception is TimeoutException)
                throw new TimeoutException($"Login V2 did not respond. {details}");
            throw new PlaywrightException($"The action on Login V2 failed. {details}");
        }
    }

    private async Task Goto(Uri url)
    {
        using var watch = new ClientNavigationWatch(_page);
        try
        {
            await _page.GotoAsync(url.ToString(), new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        }
        catch (PlaywrightException) when (watch.ClientFailed)
        {
            // The client origin has no listener; RedirectCapture already recorded the redirect.
        }
    }

    // Login V2 renders its forms before its scripts run. The scripts then drop what was typed or clicked before.
    private async Task WaitUntilInteractive(ILocator element, string name)
    {
        await Act(name, () => element.WaitForAsync());
        await Act(name, () => _page.WaitForLoadStateAsync(LoadState.NetworkIdle));
    }

    private async Task OpenRegistration(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await Click("register-button");
    }

    private async Task SubmitRegistration(
        string email,
        string password,
        string firstName,
        CancellationToken cancellationToken
    )
    {
        await FillRegistration(email, firstName, cancellationToken);
        await Click(TestIds.Submit);
        await SubmitRegistrationPassword(password, cancellationToken);
    }

    private async Task SubmitRegistrationPassword(string password, CancellationToken cancellationToken)
    {
        await Fill(TestIds.Password, password);
        await Fill("password-confirm-text-input", password);
        await CheckLegalBoxes(cancellationToken);
        await PacedPost(TestIds.Submit, cancellationToken);
    }

    private async Task<IReadOnlyList<string>> VisibleTestIds(CancellationToken cancellationToken)
    {
        List<string> ids = [];
        var elements = await _page.Locator("[data-testid]").AllAsync();
        foreach (var element in elements)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await element.IsVisibleAsync() && await element.GetAttributeAsync("data-testid") is { } id)
                ids.Add(id);
        }
        ids.Sort(StringComparer.Ordinal);
        return ids;
    }

    private async Task FillRegistration(string email, string firstName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var firstNameInput = _page.GetByTestId(TestIds.FirstName);
        await WaitUntilInteractive(firstNameInput, TestIds.FirstName);
        await Fill(TestIds.FirstName, firstName);
        await Fill("lastname-text-input", "Parent");
        await Fill("email-text-input", email);
        await Click("password-radio");
    }

    private async Task CheckLegalBoxes(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var checkboxes = await _page.Locator("input[type=checkbox]").AllAsync();
        foreach (var checkbox in checkboxes)
        {
            if (await checkbox.IsVisibleAsync())
                await Act("legal checkbox", () => checkbox.CheckAsync());
        }
    }

    private async Task FillNewPassword(string code, string password, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await Fill(TestIds.Code, code);
        await Fill(TestIds.PasswordSet, password);
        await Fill("password-set-confirm-text-input", password);
    }

    private async Task SubmitNewPassword(CancellationToken cancellationToken)
    {
        using var secondPost = new SecondResponseWatch(_page, IsPasswordSetPost);
        await _page.RunAndWaitForResponseAsync(() => Click(TestIds.Submit), IsPasswordSetPost);
        // After a successful change, Login V2's set-password form signs in with a second post to the same URL, and
        // the proxy rate-limits that post like a password step, so the pacer has to count from it.
        if (!await secondPost.Wait(_secondPostTimeout, cancellationToken))
            throw new TimeoutException("The set-password form did not send its sign-in post after the change.");
    }

    // The proxy counts a password step when the post arrives, which can be long after the click.
    private async Task PacedPost(string buttonId, CancellationToken cancellationToken)
    {
        await _pacer.WaitTurn(cancellationToken);
        var response = await PostPasswordStep(buttonId);
        if (response.Status == 429)
            throw new InvalidOperationException("The identity proxy refused a paced password step with 429.");
    }

    private Task<IResponse> PostPasswordStep(string buttonId) =>
        Recorded(() =>
            _page.RunAndWaitForResponseAsync(() => Click(buttonId), response => IsPost(response, "/password"))
        );

    private async Task Paced(Func<Task> action, CancellationToken cancellationToken)
    {
        await _pacer.WaitTurn(cancellationToken);
        await Recorded(action);
    }

    private async Task Recorded(Func<Task> action)
    {
        try
        {
            await action();
        }
        finally
        {
            _pacer.Record();
        }
    }

    private async Task<T> Recorded<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        finally
        {
            _pacer.Record();
        }
    }

    private static bool IsPasswordSetPost(IResponse response) => IsPost(response, "/password/set");

    private static bool IsPost(IResponse response, string pathSuffix) =>
        response.Request.Method == "POST"
        && new Uri(response.Url).AbsolutePath.EndsWith(pathSuffix, StringComparison.Ordinal);

    private async Task<IResponse> Submit(string password, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await Fill(TestIds.Password, password);
        return await PostPasswordStep(TestIds.Submit);
    }

    private static class TestIds
    {
        public const string LoginName = "username-text-input";
        public const string FirstName = "firstname-text-input";
        public const string Password = "password-text-input";
        public const string PasswordSet = "password-set-text-input";
        public const string Code = "code-text-input";
        public const string Submit = "submit-button";
        public const string Error = "error";
    }
}
