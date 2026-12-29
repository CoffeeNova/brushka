using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

// The command line of chrome-devtools-mcp. Its first command starts a background process, which holds the connection.
internal sealed partial class PageTool
{
    // Keeps the background process apart from one that the developer uses.
    private const string SessionId = "b12a5cec";
    private static readonly TimeSpan CallTimeout = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan FindTimeout = TimeSpan.FromSeconds(30);
    private readonly CheckFolder _folder;

    public PageTool(CheckFolder folder) => _folder = folder;

    public async Task Start(DevTools devTools, CancellationToken cancellationToken)
    {
        string[] arguments =
        [
            "start",
            $"--wsEndpoint={devTools.BrowserAddress}",
            $"--allowedUrlPattern={DevEnvironment.PanelHostUrl}/*",
            $"--allowedUrlPattern={DevEnvironment.ZitadelUrl}/*",
            $"--workspace={_folder.Root}",
            "--no-usage-statistics",
            "--no-performance-crux",
        ];
        Require("start", await Run(arguments, cancellationToken));
    }

    public async Task Stop(CancellationToken cancellationToken) =>
        Require("stop", await Run(["stop"], cancellationToken));

    // Without its background process the tool would start a browser on the PC and work there.
    public async Task RequireRunning(CancellationToken cancellationToken)
    {
        var result = await Run(["status"], cancellationToken);
        if (!result.Output.Contains("daemon is running", StringComparison.Ordinal))
            throw new ScriptFailure("The page tool has stopped. Run the down command, then the up command.");
    }

    public async Task<int> FindPage(string marker, CancellationToken cancellationToken)
    {
        int? pageId = null;
        await Poll.Until(
            FindTimeout,
            TimeSpan.FromSeconds(1),
            async token => (pageId = await TryFindPage(marker, token)) is not null,
            cancellationToken
        );
        return pageId ?? throw new ScriptFailure("The page tool does not see the opened tab.");
    }

    public async Task<int?> TryFindPage(string marker, CancellationToken cancellationToken)
    {
        var lines = await ListPages(cancellationToken);
        var line = lines.FirstOrDefault(line => line.Contains(marker, StringComparison.Ordinal));
        return line is null ? null : Number(line);
    }

    public async Task<bool> HasPage(int pageId, CancellationToken cancellationToken)
    {
        var lines = await ListPages(cancellationToken);
        return lines.Any(line => Number(line) == pageId);
    }

    public async Task Navigate(int pageId, string url, CancellationToken cancellationToken) =>
        Require("navigate_page", await Run(["navigate_page", $"{pageId}", "--url", url], cancellationToken));

    public async Task Capture(int pageId, string file, CancellationToken cancellationToken) =>
        Require("take_screenshot", await Run(["take_screenshot", $"{pageId}", "--filePath", file], cancellationToken));

    public async Task<JsonNode?> Evaluate(int pageId, string function, CancellationToken cancellationToken)
    {
        var result = await Run(["evaluate_script", function, "--pageId", $"{pageId}"], cancellationToken);
        return JsonBlock().Match(result.Output) is { Success: true } match
            ? JsonNode.Parse(match.Groups[1].Value)
            : throw new ScriptFailure($"The page refused a script: {Text(result).Split('\n')[0].Trim()}");
    }

    // Some commands answer with a list of all tabs that have an address of the panel or Zitadel. On a phone one of
    // them can be the owner's, so the list never leaves this class.
    public async Task<CommandResult> Run(IEnumerable<string> arguments, CancellationToken cancellationToken)
    {
        var result = await RunUnfiltered(arguments, cancellationToken);
        return result with { Output = PageList().Replace(result.Output, string.Empty) };
    }

    private async Task<string[]> ListPages(CancellationToken cancellationToken)
    {
        var result = await RunUnfiltered(["list_pages"], cancellationToken);
        return result.Output.Split('\n');
    }

    private static int? Number(string line) =>
        PageNumber().Match(line) is { Success: true } match
            ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)
            : null;

    // Starts the script file and not its .cmd wrapper, which removes double quotes from arguments.
    private Task<CommandResult> RunUnfiltered(IEnumerable<string> arguments, CancellationToken cancellationToken)
    {
        var entry = Path.Combine(_folder.Package, "out", "Default", "gen", "src", "bin", "chrome-devtools.js");
        var startInfo = new ProcessStartInfo(NodeTools.Find(NodeTools.Node), [entry, .. arguments])
        {
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        startInfo.Environment["CHROME_DEVTOOLS_SESSION_ID"] = SessionId;
        startInfo.Environment["CHROME_DEVTOOLS_MCP_NO_USAGE_STATISTICS"] = "1";
        startInfo.Environment["CHROME_DEVTOOLS_MCP_NO_UPDATE_CHECKS"] = "1";
        return TimeLimit.Run(
            CallTimeout,
            "The page tool does not answer.",
            token => Command.Capture(startInfo, token),
            cancellationToken
        );
    }

    private static void Require(string command, CommandResult result)
    {
        if (result.ExitCode != 0)
            throw new ScriptFailure($"The page tool failed at {command}: {Text(result)}");
    }

    private static string Text(CommandResult result) => (result.Output + result.Error).Trim();

    // Up to the next heading.
    [GeneratedRegex(@"^## Pages\r?\n(?:(?!## ).*(?:\n|\z))*?(?=## |\z)", RegexOptions.Multiline)]
    private static partial Regex PageList();

    [GeneratedRegex(@"^\s*(\d+):")]
    private static partial Regex PageNumber();

    [GeneratedRegex(@"```json\s*(.*?)\s*```", RegexOptions.Singleline)]
    private static partial Regex JsonBlock();
}
