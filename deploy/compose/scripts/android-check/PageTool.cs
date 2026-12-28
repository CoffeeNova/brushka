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
        for (var attempt = 0; attempt < 15; attempt++)
        {
            var result = await RunUnfiltered(["list_pages"], cancellationToken);
            var line = result
                .Output.Split('\n')
                .FirstOrDefault(line => line.Contains(marker, StringComparison.Ordinal));
            if (line is not null && PageNumber().Match(line) is { Success: true } match)
                return int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);

            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }

        throw new ScriptFailure("The page tool does not see the opened tab.");
    }

    public async Task Navigate(int pageId, string url, CancellationToken cancellationToken) =>
        Require("navigate_page", await Run(["navigate_page", $"{pageId}", "--url", url], cancellationToken));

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
        return Command.Capture(startInfo, cancellationToken);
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
