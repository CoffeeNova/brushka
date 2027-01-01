using Brushka.E2ETests.Support.Login;
using Microsoft.Playwright;

namespace Brushka.Web.E2ETests.Browsing;

internal sealed class PanelBrowser : IAsyncDisposable
{
    private readonly FailureEvidence _evidence;
    private bool _disposed;

    private PanelBrowser(IBrowserContext context, IPage page, PasswordPacer pacer, FailureEvidence evidence)
    {
        _evidence = evidence;
        Context = context;
        Panel = new PanelPage(page);
        Login = new LoginV2(page, pacer);
    }

    public IBrowserContext Context { get; }
    public PanelPage Panel { get; }
    public LoginV2 Login { get; }

    public static async Task<PanelBrowser> Open(
        IBrowser browser,
        PasswordPacer pacer,
        FailureEvidence evidence,
        BrowserNewContextOptions? options = null
    )
    {
        options ??= new BrowserNewContextOptions();
        options.Locale ??= Defaults.Locale;
        options.ViewportSize ??= Defaults.Window;
        var context = await browser.NewContextAsync(options);
        return await Start(context, pacer, evidence);
    }

    public static async Task<PanelBrowser> OpenProfile(
        IBrowserType chromium,
        string profileFolder,
        PasswordPacer pacer,
        FailureEvidence evidence
    )
    {
        var options = new BrowserTypeLaunchPersistentContextOptions
        {
            Headless = true,
            Locale = Defaults.Locale,
            ViewportSize = Defaults.Window,
        };
        var context = await chromium.LaunchPersistentContextAsync(profileFolder, options);
        return await Start(context, pacer, evidence);
    }

    public Task SaveEvidence(TestOutcome outcome) =>
        _disposed ? Task.CompletedTask : _evidence.Save(Context, Panel.Page, outcome);

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;
        _disposed = true;
        await Context.CloseAsync();
    }

    private static async Task<PanelBrowser> Start(
        IBrowserContext context,
        PasswordPacer pacer,
        FailureEvidence evidence
    )
    {
        try
        {
            await evidence.Start(context);
            var page = await context.NewPageAsync();
            return new PanelBrowser(context, page, pacer, evidence);
        }
        catch
        {
            await context.CloseAsync();
            throw;
        }
    }

    private static class Defaults
    {
        public const string Locale = "en-US";

        public static ViewportSize Window => new() { Width = 1440, Height = 900 };
    }
}
