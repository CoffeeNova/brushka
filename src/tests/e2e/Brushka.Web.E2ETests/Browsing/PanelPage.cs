using System.Text.Json;
using System.Text.RegularExpressions;
using Brushka.E2ETests.Support.Stack;
using Microsoft.Playwright;

namespace Brushka.Web.E2ETests.Browsing;

internal sealed class PanelPage
{
    private const string SessionCookiePrefix = "__Host-Http-brushka";

    // Starts every request before it awaits one. Playwright has no time limit for a script.
    private const string SendScript = """
        async requests => JSON.stringify(await Promise.all(requests.map(async ([method, path]) => {
            const response = await fetch(path, {
                method,
                headers: { 'X-CSRF': '1' },
                signal: AbortSignal.timeout(60000)
            });
            return { status: response.status, content: await response.text() };
        })))
        """;

    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan _interval = TimeSpan.FromMilliseconds(100);

    public PanelPage(IPage page)
    {
        Page = page;
    }

    public IPage Page { get; }

    public ILocator Navigation => Page.GetByRole(AriaRole.Navigation, new() { Name = "Sections", Exact = true });

    public ILocator SourceLink => Page.GetByRole(AriaRole.Link, new() { Name = "Source code", Exact = true });

    // Only visible ones: the page always holds the hidden error bar of Blazor.
    public ILocator Message =>
        Page.Locator(".message, [role=alert]").Filter(new LocatorFilterOptions { Visible = true });

    public Task Open(string path) => Page.GotoAsync($"{ClientAddress.Origin}{path}");

    public Task PressSignIn() => Button("Sign in").ClickAsync();

    public Task PressCreateAccount() => Button("Create account").ClickAsync();

    public Task PressSignOut() => SignOutButton.ClickAsync();

    public Task PressTryAgain() => Button("Try again").ClickAsync();

    public Task OpenSection(string name) => SectionLink(name).ClickAsync();

    public ILocator SectionLink(string name) =>
        Navigation.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = name, Exact = true });

    public Task WaitForHeading(string text) =>
        Page.GetByRole(
                AriaRole.Heading,
                new PageGetByRoleOptions
                {
                    Name = text,
                    Exact = true,
                    Level = 1,
                }
            )
            .WaitForAsync();

    public Task WaitForButton(string name) => Button(name).WaitForAsync();

    public Task WaitForParentName(string name) =>
        Page.GetByRole(AriaRole.Banner).GetByText(name, new LocatorGetByTextOptions { Exact = true }).WaitForAsync();

    public Task WaitForText(string text) => Page.GetByText(text).WaitForAsync();

    public Task WaitUntilSignedIn() => SignOutButton.WaitForAsync();

    public Task DeleteSessionCookies() =>
        Page.Context.ClearCookiesAsync(
            new BrowserContextClearCookiesOptions { NameRegex = new Regex($"^{SessionCookiePrefix}") }
        );

    public Task WaitForAddress(string pathAndQuery, CancellationToken cancellationToken) =>
        WaitForUrl(pathAndQuery, url => url.AbsoluteUri == $"{ClientAddress.Origin}{pathAndQuery}", cancellationToken);

    // Compares no query: it holds the ID of the sign-in.
    public Task WaitForProviderPage(string path, CancellationToken cancellationToken) =>
        WaitForUrl(
            path,
            url => !ClientAddress.IsClientUrl(url.AbsoluteUri) && url.AbsolutePath == path,
            cancellationToken
        );

    public async Task<PanelReply> Send(HttpMethod method, string path)
    {
        var replies = await Send([
            [method.Method, path],
        ]);
        return replies[0];
    }

    public Task<IReadOnlyList<PanelReply>> SendTogether(IReadOnlyList<string> paths) =>
        Send([.. paths.Select(path => new[] { MethodOf(path).Method, path })]);

    public async Task<IReadOnlyList<BrowserContextCookiesResult>> SessionCookies()
    {
        var cookies = await Page.Context.CookiesAsync();
        return [.. cookies.Where(cookie => IsSessionCookie(cookie.Name))];
    }

    // Not WaitForURLAsync: its timeout message lists every visited address, and one of them holds a code.
    private async Task WaitForUrl(string expected, Func<Uri, bool> isExpected, CancellationToken cancellationToken)
    {
        var isThere = await Polling.Until(
            _ => Task.FromResult(isExpected(new Uri(Page.Url))),
            _timeout,
            _interval,
            cancellationToken
        );
        if (!isThere)
            throw new TimeoutException($"The browser is at {new Uri(Page.Url).AbsolutePath}, not at {expected}.");
    }

    private async Task<IReadOnlyList<PanelReply>> Send(string[][] requests)
    {
        var json = await Page.EvaluateAsync<string>(SendScript, requests);
        return JsonSerializer.Deserialize<IReadOnlyList<PanelReply>>(json, JsonSerializerOptions.Web)!;
    }

    private ILocator SignOutButton => Button("Sign out");

    private ILocator Button(string name) => Page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    private static HttpMethod MethodOf(string path) => path == PanelPaths.Parents ? HttpMethod.Post : HttpMethod.Get;

    private static bool IsSessionCookie(string name) => name.StartsWith(SessionCookiePrefix, StringComparison.Ordinal);
}
