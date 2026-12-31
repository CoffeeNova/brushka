using Microsoft.Playwright;

namespace Brushka.Web.E2ETests.Browsing;

internal sealed class FailureEvidence
{
    private const string FolderVariable = "E2E_EVIDENCE_DIR";

    private static int _count;

    private readonly string? _folder;
    private readonly string _fileName;

    public FailureEvidence(string? folder, string testName)
    {
        _folder = string.IsNullOrWhiteSpace(folder) ? null : folder;
        _fileName = $"{ToFileName(testName)}-{Interlocked.Increment(ref _count)}";
    }

    public static FailureEvidence Of(string testName) =>
        new(Environment.GetEnvironmentVariable(FolderVariable), testName);

    public async Task Start(IBrowserContext context)
    {
        if (_folder is null)
            return;
        var options = new TracingStartOptions
        {
            Screenshots = true,
            Snapshots = true,
            Sources = false,
        };
        await context.Tracing.StartAsync(options);
    }

    public async Task Save(IBrowserContext context, IPage page, TestOutcome outcome)
    {
        if (_folder is null)
            return;
        if (outcome == TestOutcome.Passed)
        {
            await Try(() => context.Tracing.StopAsync());
            return;
        }
        var file = Path.Combine(_folder, _fileName);
        await Try(() => page.ScreenshotAsync(new PageScreenshotOptions { Path = $"{file}.png", FullPage = true }));
        await Try(() => context.Tracing.StopAsync(new TracingStopOptions { Path = $"{file}.zip" }));
    }

    // The failure of the test must stay the visible one. The exception text can hold an address with a code.
    private static async Task Try(Func<Task> write)
    {
        try
        {
            await write();
        }
        catch (Exception exception)
            when (exception is PlaywrightException or TimeoutException or IOException or UnauthorizedAccessException)
        {
            await TestContext.Out.WriteLineAsync($"Evidence is incomplete: {exception.GetType().Name}.");
        }
    }

    private static string ToFileName(string testName) =>
        string.Concat(testName.Select(character => IsSafe(character) ? character : '_'));

    private static bool IsSafe(char character) => char.IsAsciiLetterOrDigit(character) || character is '_' or '-';
}
