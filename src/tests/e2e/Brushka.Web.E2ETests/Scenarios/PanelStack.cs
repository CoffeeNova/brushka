using Brushka.E2ETests.Support.Login;
using Brushka.E2ETests.Support.Mail;
using Brushka.E2ETests.Support.Stack;
using Microsoft.Extensions.Configuration;
using Microsoft.Playwright;

[assembly: NonParallelizable]

namespace Brushka.Web.E2ETests.Scenarios;

[SetUpFixture]
internal sealed class PanelStack
{
    private const string ApiService = "api";

    private static readonly HttpClient _http = new();
    private static readonly PasswordPacer _pacer = new(TimeProvider.System);
    private static string? _unavailableReason;
    private static StackAddresses? _addresses;
    private static Mailpit? _mail;
    private static IPlaywright? _playwright;
    private static IBrowser? _browser;

    internal static PasswordPacer Pacer => _pacer;
    internal static StackAddresses Addresses => Required(_addresses);
    internal static Mailpit Mail => Required(_mail);
    internal static IPlaywright Playwright => Required(_playwright);
    internal static IBrowser Browser => Required(_browser);

    [OneTimeSetUp]
    public async Task SetUp()
    {
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        _addresses = StackAddresses.Read(new ConfigurationBuilder().AddEnvironmentVariables().Build());
        _unavailableReason = StackRequirement.FindMissingOptIn(
            Environment.GetEnvironmentVariable(StackRequirement.OptInVariable)
        ) ?? await PanelStackProbe.FindUnavailableReason(_addresses, _http, cancellationToken);
        if (_unavailableReason is not null)
            return;
        _mail = new Mailpit(_http, _addresses.Mailpit);
        Chromium.Install();
        _playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        if (_browser is not null)
            await _browser.CloseAsync();
        _playwright?.Dispose();
        _http.Dispose();
    }

    internal static void Require() => StackRequirement.Require(_unavailableReason);

    internal static Task<ServiceOutage> StopApi() =>
        ServiceOutage.Begin(token => ComposeStack.Stop(ApiService, token), StartApi);

    private static T Required<T>(T? value)
        where T : class => value ?? throw new InvalidOperationException("E2E stack is unavailable.");

    private static async Task StartApi(CancellationToken cancellationToken)
    {
        await ComposeStack.Start(ApiService, cancellationToken);
        while (await Reachability.FindProblem(Reachability.Ready(Addresses.Api), _http, cancellationToken) is not null)
            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
    }
}
