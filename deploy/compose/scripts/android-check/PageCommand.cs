internal sealed class PageCommand
{
    private const string EvaluateScript = "evaluate_script";

    // Commands that list, select, open, or close tabs are missing on purpose.
    private static readonly string[] AllowedCommands =
    [
        "take_snapshot",
        "click",
        "fill",
        "type_text",
        "press_key",
        "navigate_page",
        EvaluateScript,
        "take_screenshot",
        "list_console_messages",
    ];

    private static readonly string[] FixedOptions = ["--pageId", "--sessionId", "--serviceWorkerId", "--outputFormat"];
    private readonly CheckFolder _folder;
    private readonly CheckStore _store;
    private readonly PageTool _tool;

    public PageCommand(CheckFolder folder, CheckStore store)
    {
        _folder = folder;
        _store = store;
        _tool = new PageTool(folder);
    }

    public async Task<int> Run(PageInvocation invocation, CancellationToken cancellationToken)
    {
        if (FindMisuse(invocation) is { } misuse)
        {
            Console.Error.WriteLine(misuse);
            return 2;
        }

        using var check = await RunningCheck.Open(_folder, _store, _tool, cancellationToken);
        var result = await _tool.Run(Arguments(invocation, check.State.OpenPage), cancellationToken);
        Console.Out.Write(result.Output);
        Console.Error.Write(result.Error);
        return result.ExitCode;
    }

    private static string? FindMisuse(PageInvocation invocation)
    {
        if (!AllowedCommands.Contains(invocation.Command))
            return $"{invocation.Command} is not available. Commands: {string.Join(", ", AllowedCommands)}.";

        var option = FixedOptions.FirstOrDefault(option => invocation.Arguments.Any(given => IsOption(given, option)));
        return option is null ? null : $"{option} is set by the script.";
    }

    // The page tool also accepts the option in kebab case and in the form --name=value.
    private static bool IsOption(string argument, string option)
    {
        var name = argument.Split('=')[0].Replace("-", string.Empty, StringComparison.Ordinal);
        return argument.StartsWith("--", StringComparison.Ordinal)
            && name.Equals(option.TrimStart('-'), StringComparison.OrdinalIgnoreCase);
    }

    private static string[] Arguments(PageInvocation invocation, int pageId) =>
        invocation.Command == EvaluateScript
            ? [invocation.Command, .. invocation.Arguments, "--pageId", $"{pageId}"]
            : [invocation.Command, $"{pageId}", .. invocation.Arguments];
}
